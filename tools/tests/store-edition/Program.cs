using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;
using YajesPlus.StoreApp;

// Microsoft Store edition: pure rules (StoreLogic) and the edition gates in the app source. No app, no network.
internal static class Program
{
	private static int passed;
	private static readonly List<string> failures = new List<string>();
	private static readonly StringBuilder Report = new StringBuilder();

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passed++;
			Report.AppendLine("- ok: " + name);
		}
		else
		{
			failures.Add(name);
			Report.AppendLine("- FAILED: " + name + (detail.Length > 0 ? " -> " + detail : ""));
		}
	}

	private static StoreRecipient P(string phone, bool optIn = false, bool optOut = false, string name = "")
	{
		return new StoreRecipient { Phone = phone, OptIn = optIn, OptOut = optOut, Name = name };
	}

	/// <summary>The Store edition's own rule (YajesForm.StoreEdition.cs StoreUnlocked): a key, or the trial.</summary>
	private static bool YajesStoreRule(bool key, bool trial)
	{
		return key || trial;
	}

	private static string Root()
	{
		string dir = AppContext.BaseDirectory;
		while (dir != null && !File.Exists(Path.Combine(dir, "YajesPlus.csproj")))
		{
			dir = Path.GetDirectoryName(dir);
		}
		return dir ?? Directory.GetCurrentDirectory();
	}

	private static string Body(string source, string signature)
	{
		int start = source.IndexOf(signature, StringComparison.Ordinal);
		if (start < 0)
		{
			return "";
		}
		return source.Substring(start, Math.Min(900, source.Length - start));
	}

	/// <summary>1.0.35: the whole method that starts at <paramref name="signature"/> (braces balanced; Body() stops at 900 characters).</summary>
	private static string Method(string source, string signature)
	{
		int start = source.IndexOf(signature, StringComparison.Ordinal);
		if (start < 0)
		{
			return "";
		}
		int open = source.IndexOf('{', start);
		int depth = 0;
		for (int i = open; i >= 0 && i < source.Length; i++)
		{
			if (source[i] == '{') depth++;
			else if (source[i] == '}' && --depth == 0) return source.Substring(start, i - start + 1);
		}
		return source.Substring(start);
	}

	/// <summary>1.0.34: the string literals and identifiers of C# source that the Store edition compiles (STORE_EDITION
	/// defined): lines inside a false #if / #else branch and comments are skipped. Handles regular, verbatim and
	/// interpolated strings and char literals.</summary>
	private static List<string> StoreCompiledTokens(string source)
	{
		StringBuilder active = new StringBuilder();
		Stack<bool> live = new Stack<bool>();
		foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
		{
			string line = raw.Trim();
			if (line.StartsWith("#if ", StringComparison.Ordinal))
			{
				string cond = line.Substring(4).Trim();
				bool value = cond == "STORE_EDITION" ? true : cond == "!STORE_EDITION" ? false : true;
				live.Push(value);
				active.Append('\n');
				continue;
			}
			if (line.StartsWith("#else", StringComparison.Ordinal))
			{
				live.Push(!live.Pop());
				active.Append('\n');
				continue;
			}
			if (line.StartsWith("#endif", StringComparison.Ordinal))
			{
				live.Pop();
				active.Append('\n');
				continue;
			}
			active.Append(live.All(v => v) ? raw : "").Append('\n');
		}
		string s = active.ToString();
		List<string> tokens = new List<string>();
		int i = 0;
		while (i < s.Length)
		{
			char c = s[i];
			if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
			{
				while (i < s.Length && s[i] != '\n') i++;
				continue;
			}
			if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
			{
				int end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
				i = end < 0 ? s.Length : end + 2;
				continue;
			}
			if (c == '\'')
			{
				i++;
				while (i < s.Length && s[i] != '\'' && s[i] != '\n') i += s[i] == '\\' ? 2 : 1;
				i++;
				continue;
			}
			bool verbatim = (c == '@' && i + 1 < s.Length && s[i + 1] == '"') || (c == '$' && i + 2 < s.Length && s[i + 1] == '@' && s[i + 2] == '"') || (c == '@' && i + 2 < s.Length && s[i + 1] == '$' && s[i + 2] == '"');
			if (verbatim || c == '"' || (c == '$' && i + 1 < s.Length && s[i + 1] == '"'))
			{
				while (s[i] != '"') i++;
				int start = ++i;
				StringBuilder text = new StringBuilder();
				while (i < s.Length)
				{
					if (verbatim && s[i] == '"' && i + 1 < s.Length && s[i + 1] == '"') { text.Append('"'); i += 2; continue; }
					if (!verbatim && s[i] == '\\') { text.Append(s, i, Math.Min(2, s.Length - i)); i += 2; continue; }
					if (s[i] == '"' || (!verbatim && s[i] == '\n')) break;
					text.Append(s[i]);
					i++;
				}
				i++;
				tokens.Add(text.ToString());
				continue;
			}
			if (char.IsLetter(c) || c == '_')
			{
				int start = i;
				while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
				tokens.Add(s.Substring(start, i - start));
				continue;
			}
			i++;
		}
		return tokens;
	}

	private static int Main()
	{
		// ---- consent and opt-out ----------------------------------------------------------------------------------
		{
			List<StoreRecipient> people = new List<StoreRecipient>
			{
				P("0501111111", optIn: true, name: "A"),
				P("966501111111", optIn: true, name: "A again (same number, other form)"),
				P("0502222222"),                       // no consent recorded
				P("0503333333", optIn: true, optOut: true), // agreed once, then opted out
				P("12"),                               // not a phone number
				P("+966 50 444 4444", optIn: true)
			};
			StorePlan plan = StoreLogic.Plan(people, confirmedAgreed: false);
			Check("only people who agreed get it without confirmation", plan.Send.Count == 2, plan.Send.Count.ToString());
			Check("the same number in two forms is sent once", plan.Duplicates == 1, plan.Duplicates.ToString());
			Check("no consent is counted", plan.NoConsent == 1, plan.NoConsent.ToString());
			Check("opted out is never sent (even with an old opt-in)", plan.OptedOut == 1 && plan.Send.All(p => p.Phone != "966503333333"));
			Check("invalid numbers are counted", plan.Invalid == 1, plan.Invalid.ToString());
			Check("numbers are international digits", plan.Send.All(p => Regex.IsMatch(p.Phone, "^9665\\d{8}$")), string.Join(",", plan.Send.Select(p => p.Phone)));
			Check("plan without confirmation does not use it", !plan.UsesConfirmation);

			StorePlan confirmed = StoreLogic.Plan(people, confirmedAgreed: true);
			Check("with the sender's confirmation people without a record are included", confirmed.Send.Count == 3 && confirmed.UsesConfirmation, confirmed.Send.Count.ToString());
			Check("confirmation never brings back an opted-out person", confirmed.OptedOut == 1 && confirmed.Send.All(p => p.Phone != "966503333333"));
			Check("empty audience gives an empty plan", StoreLogic.Plan(new List<StoreRecipient>(), true).Send.Count == 0);
		}

		// ---- numbers read like the 1.0.27 contacts code (WaJid): a linked id is never a phone number --------------
		{
			Check("a @c.us id gives its number", StoreLogic.NormalizePhone("966501234567@c.us") == "966501234567", StoreLogic.NormalizePhone("966501234567@c.us"));
			Check("a device suffix is dropped", StoreLogic.NormalizePhone("966501234567:12@s.whatsapp.net") == "966501234567", StoreLogic.NormalizePhone("966501234567:12@s.whatsapp.net"));
			Check("a @lid id is not a number", StoreLogic.NormalizePhone("136395842617482@lid") == "");
			Check("a lid: key is not a number", StoreLogic.NormalizePhone("lid:136395842617482") == "");
			Check("15 digits no plan uses (an old saved linked id) are not a number", StoreLogic.NormalizePhone("+136395842617482") == "");
			Check("a group is not a number", StoreLogic.NormalizePhone("120363012345678901@g.us") == "");
			Check("a local Saudi number still works", StoreLogic.NormalizePhone("0501234567", "966", true) == "966501234567", StoreLogic.NormalizePhone("0501234567", "966", true));
			StorePlan lidPlan = StoreLogic.Plan(new List<StoreRecipient>
			{
				new StoreRecipient { Phone = "lid:136395842617482", OptIn = true },
				new StoreRecipient { Phone = "966501234567@c.us", OptIn = true },
			}, confirmedAgreed: false);
			Check("a linked id in an audience is counted invalid, never sent", lidPlan.Invalid == 1 && lidPlan.Send.Count == 1 && lidPlan.Send[0].Phone == "966501234567", lidPlan.Invalid + "/" + lidPlan.Send.Count);
		}
		Check("STOP is a stop word", StoreLogic.IsStopWord(" Stop. "));
		Check("إيقاف is a stop word", StoreLogic.IsStopWord("إيقاف"));
		Check("a normal reply is not a stop word", !StoreLogic.IsStopWord("stop by tomorrow"));

		// ---- opt-out line -----------------------------------------------------------------------------------------
		{
			string ar = StoreLogic.WithOptOutLine("أهلًا أحمد", true);
			Check("Arabic message gets the Arabic opt-out line", ar.EndsWith(StoreLogic.OptOutLineArabic) && ar.Contains("\n\n"), ar);
			string en = StoreLogic.WithOptOutLine("Hello Ahmed", true);
			Check("English message gets the English opt-out line", en.EndsWith(StoreLogic.OptOutLineEnglish), en);
			Check("the line is not added twice", StoreLogic.WithOptOutLine(ar, true) == ar);
			Check("off leaves the message as written", StoreLogic.WithOptOutLine("Hello  ", false) == "Hello");
			Check("own line is used", StoreLogic.WithOptOutLine("Hi", true, "Text NO to stop").EndsWith("Text NO to stop"));
		}

		// ---- click-to-chat links (assisted send) ----------------------------------------------------------------
		{
			string app = StoreLogic.ClickToChatUrl("+966 50 123 4567", "أهلًا أحمد\nسطر 2 & 50%", true);
			Check("app link is whatsapp://send with the number digits", app.StartsWith("whatsapp://send?phone=966501234567&text="), app);
			Check("text is URL-encoded (Arabic, newline, &, %)", app.Contains("%0A") && app.Contains("%26") && app.Contains("%25") && !app.Contains(" "), app);
			string web = StoreLogic.ClickToChatUrl("966501234567", "Hi", false);
			Check("web link is wa.me", web == "https://wa.me/966501234567?text=Hi", web);
			Check("no text gives a plain link", StoreLogic.ClickToChatUrl("966501234567", "", false) == "https://wa.me/966501234567");
			string longText = new string('ب', 20000);
			Check("long text is encoded without error", StoreLogic.ClickToChatUrl("966501234567", longText, true).Length > 20000);
			bool threw = false;
			try
			{
				StoreLogic.ClickToChatUrl("", "x", true);
			}
			catch (ArgumentException)
			{
				threw = true;
			}
			Check("no number refuses", threw);
			Check("mask keeps the last 4 digits", StoreLogic.Mask("966501234567").EndsWith("4567") && !StoreLogic.Mask("966501234567").Contains("96650"));
		}

		// ---- free daily allowance ---------------------------------------------------------------------------------
		{
			string today = StoreLogic.DayKey(new DateTime(2026, 12, 24, 23, 30, 0));
			Check("day key is the local date", today == "2026-12-24", today);
			Check("count from another day is 0", StoreLogic.UsedToday("2026-12-23", 25, today) == 0);
			Check("count from today is kept", StoreLogic.UsedToday("2026-12-24", 7, today) == 7);
			// Owner, 27 Dec 2026: nothing free after the trial. Locked (no key, trial over) = nothing may go out; a key or the trial = no cap.
			Check("nothing free after the trial: locked allows nothing", StoreLogic.FreeDailyMessages == 0 && StoreLogic.Remaining(false, 0) == 0 && StoreLogic.Remaining(false, 7) == 0);
			Check("locked remaining never below 0", StoreLogic.Remaining(false, 999) == 0);
			Check("a key or the trial removes the limit", StoreLogic.Remaining(true, 999) == int.MaxValue);
		}

		// ---- Cloud API requests ---------------------------------------------------------------------------------
		{
			JObject text = StoreLogic.CloudTextPayload("+966501234567", "Hi");
			Check("text payload", (string)text["messaging_product"] == "whatsapp" && (string)text["to"] == "966501234567" && (string)text["type"] == "text" && (string)text["text"]["body"] == "Hi", text.ToString());
			JObject tpl = StoreLogic.CloudTemplatePayload("966501234567", " order_ready ", "ar", new List<string> { "أحمد", "", "line\nbreak" });
			JArray parameters = (JArray)tpl["template"]["components"][0]["parameters"];
			Check("template payload has name and language", (string)tpl["template"]["name"] == "order_ready" && (string)tpl["template"]["language"]["code"] == "ar", tpl.ToString());
			Check("template body parameters in order", parameters.Count == 3 && (string)parameters[0]["text"] == "أحمد", tpl.ToString());
			Check("empty parameter becomes a dash (Meta refuses empty)", (string)parameters[1]["text"] == "-");
			Check("parameter has no line break (Meta refuses them)", !((string)parameters[2]["text"]).Contains("\n"));
			Check("template without variables has no components", StoreLogic.CloudTemplatePayload("966501234567", "hello_world", "en_US", null)["template"]["components"] == null);
			Check("parameters split on commas, Arabic comma and lines", StoreLogic.SplitParameters("[NAME], [DATE]،x\ny").Count == 4);
			Check("graph base keeps a valid version that is not older than the default", StoreLogic.GraphBase("v28.0") == "https://graph.facebook.com/v28.0/");
			Check("graph base refuses anything else", StoreLogic.GraphBase("../evil") == "https://graph.facebook.com/" + StoreLogic.DefaultApiVersion + "/");
			Check("Meta ids are digits", StoreLogic.IsMetaId("106540352242922") && !StoreLogic.IsMetaId("12a45") && !StoreLogic.IsMetaId("123"));
		}

		// ---- 1.0.35: Graph API version (v21.0 is switched off by Meta on 21 Jan 2027) ------------------------------
		{
			// Retirement dates from developers.facebook.com/docs/graph-api/changelog (read 28 Dec 2026). Up to 1.0.34 the
			// default (and every saved setting) was v21.0, so every Cloud API send would have failed from 21 Jan 2027.
			var retired = new Dictionary<string, DateTime>
			{
				["v19.0"] = new DateTime(2026, 5, 21), ["v20.0"] = new DateTime(2026, 9, 24), ["v21.0"] = new DateTime(2027, 1, 21),
				["v22.0"] = new DateTime(2027, 5, 20), ["v23.0"] = new DateTime(2027, 10, 8), ["v24.0"] = new DateTime(2028, 2, 18),
				["v25.0"] = new DateTime(2028, 7, 29)
			};
			DateTime safeUntil = new DateTime(2026, 12, 28).AddDays(365);
			Check("default Graph API version is not retired within a year (" + StoreLogic.DefaultApiVersion + ")",
				!retired.TryGetValue(StoreLogic.DefaultApiVersion, out DateTime end) || end > safeUntil, StoreLogic.DefaultApiVersion);
			Check("default Graph API version is v27.0 (newest stable, 4 Nov 2026)", StoreLogic.DefaultApiVersion == "v27.0");
			Check("a saved v21.0 (the old default) is moved up to the default", StoreLogic.EffectiveApiVersion("v21.0") == StoreLogic.DefaultApiVersion
				&& StoreLogic.GraphBase("v21.0") == "https://graph.facebook.com/" + StoreLogic.DefaultApiVersion + "/");
			Check("every saved version older than the default is moved up", new[] { "v2.0", "v20.0", "v22.0", "v23.0", "v24.0", "v25.0", "v26.0", "v26.9" }.All(v => StoreLogic.EffectiveApiVersion(v) == StoreLogic.DefaultApiVersion));
			Check("a newer valid version is kept", StoreLogic.EffectiveApiVersion(" v28.0 ") == "v28.0" && StoreLogic.EffectiveApiVersion("v100.0") == "v100.0");
			Check("empty / bad versions use the default", new[] { null, "", "27.0", "v27", "v27.0/", "../v99.0", "V28.0" }.All(v => StoreLogic.EffectiveApiVersion(v) == StoreLogic.DefaultApiVersion));
			string root = Root();
			string web = File.ReadAllText(Path.Combine(root, "YajesPlus", "WebUI", "store.js"));
			Check("Store page shows the new default version, not v21.0", !web.Contains("v21.0") && web.Contains("\"" + StoreLogic.DefaultApiVersion + "\""));
			string source = File.ReadAllText(Path.Combine(root, "YajesPlus", "YajesForm.StoreEdition.cs"));
			Check("settings shown and saved use the effective version", source.Contains("apiVersion = StoreLogic.EffectiveApiVersion(settings.CloudApiVersion)") && source.Contains("string useVersion = StoreLogic.EffectiveApiVersion(version);"));
		}

		// ---- 1.0.35: Cloud API never sends one person twice after a crash / kill -----------------------------------
		{
			// The owner's case: the app is killed (Task Manager, Windows restart, power cut) during a Cloud API send.
			// Up to 1.0.34 the file was saved every 5 messages and "opened" (in flight) counted as pending, so after the
			// restart Continue picked the in-flight person and the up to 4 people sent since the last save again.
			List<string> afterCrash = new List<string> { "sent", "sent", "opened", "pending", "pending" };
			Check("Cloud: an in-flight (opened) person is never picked again", StoreLogic.NextToSend(afterCrash, 0, cloud: true) == 3);
			Check("Assisted: an opened chat that was not marked is offered again (the user presses Send)", StoreLogic.NextToSend(afterCrash, 0, cloud: false) == 2);
			Check("Cloud: nobody left when only in-flight / sent / failed remain", StoreLogic.NextToSend(new List<string> { "sent", "opened", "failed", "skipped", "optout" }, 0, true) == -1);
			Check("NextToSend starts at 'from' and tolerates null", StoreLogic.NextToSend(new List<string> { "pending", "pending" }, 1, true) == 1 && StoreLogic.NextToSend(null, 0, true) == -1);
			Check("Cloud: recovered in-flight becomes not confirmed (failed)", StoreLogic.RecoverStatus("opened", true) == "failed" && StoreLogic.RecoverStatus("pending", true) == "pending" && StoreLogic.RecoverStatus("sent", true) == "sent");
			Check("Assisted items are not changed by recovery", StoreLogic.RecoverStatus("opened", false) == "opened");

			// Replay of a kill at every point of a 7-person send, with the save order the app uses (save before each request).
			string source = File.ReadAllText(Path.Combine(Root(), "YajesPlus", "YajesForm.StoreEdition.cs"));
			string loop = Method(source, "private async void StoreCloudRun()");
			int mark = loop.IndexOf("item.Status = \"opened\";", StringComparison.Ordinal);
			int request = loop.IndexOf("CloudApiClient.SendAsync(", StringComparison.Ordinal);
			bool saveBeforeRequest = mark >= 0 && request > mark && loop.Substring(mark, request - mark).Contains("db.Save();");
			Check("Cloud loop saves the in-flight mark before every request", saveBeforeRequest);
			Check("Cloud loop no longer saves only every 5 messages", !loop.Contains("sinceSave"));
			for (int killAt = 0; killAt <= 7; killAt++)
			{
				int[] sends = new int[7];
				string[] memory = Enumerable.Repeat("pending", 7).ToArray();
				string[] disk = (string[])memory.Clone();
				bool killed = false;
				// First run until the kill.
				for (int step = 0; ; step++)
				{
					int i = StoreLogic.NextToSend(memory, 0, true);
					if (i < 0) { disk = (string[])memory.Clone(); break; }
					memory[i] = "opened";
					if (saveBeforeRequest) disk = (string[])memory.Clone();
					else if (step % 5 == 0) disk = (string[])memory.Clone();
					sends[i]++;
					if (step == killAt) { killed = true; break; }
					memory[i] = "sent";
				}
				// Restart: recover, then Continue to the end.
				string[] reloaded = disk.Select(st => StoreLogic.RecoverStatus(st, true)).ToArray();
				if (killed)
				{
					for (int i; (i = StoreLogic.NextToSend(reloaded, 0, true)) >= 0;)
					{
						reloaded[i] = "sent";
						sends[i]++;
					}
				}
				Check("kill during request " + (killAt + 1) + " of 7: nobody gets the message twice", sends.All(n => n <= 1), string.Join(",", sends));
			}
			Check("start-up recovers in-flight Cloud items before anything can resume", Method(source, "private void StoreStartBackground()").Contains("StoreRecoverInFlight(session)"));
			Check("a send started while the last loop was finishing is run when that loop ends", Method(source, "private async void StoreCloudRun()").Contains("!ReferenceEquals(next, session) && next.Mode == \"cloud\" && next.Status == \"running\""));
			string reminderStart = Method(source, "private WebCommandResult StoreReminderStart(JObject payload)");
			int done = reminderStart.IndexOf("reminder.Status = \"done\";", StringComparison.Ordinal);
			int start = reminderStart.IndexOf("StoreSessionStart(", StringComparison.Ordinal);
			Check("a reminder is marked done and saved before its send starts (no second start)", done >= 0 && start > done && reminderStart.Substring(done, start - done).Contains("db.Save();") && reminderStart.Contains("if (reminder.Status == \"done\")"));
			string tick = Method(source, "private void StoreReminderTick()");
			int tDone = tick.IndexOf("reminder.Status = \"done\";", StringComparison.Ordinal);
			int tStart = tick.IndexOf("StoreSessionStart(", StringComparison.Ordinal);
			Check("an automatic reminder is marked done and saved before its send starts", tDone >= 0 && tStart > tDone && tick.Substring(tDone, tStart - tDone).Contains("db.Save();"));
		}

		// ---- 1.0.36: the FULL edition's three send ways (WhatsApp Web QR, assisted, Cloud API) -------------------------
		{
			string root = Root();
			string ReadSrc(string relative) => File.ReadAllText(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
			string storeCs = ReadSrc("YajesPlus/YajesForm.StoreEdition.cs");
			string fullCs = ReadSrc("YajesPlus/YajesForm.SendMethods.cs");
			string rulesCs = ReadSrc("YajesPlus/Store/SendMethods.cs");

			// Pure rules.
			Check("full: unknown / empty method is the QR way; assisted and cloud are kept",
				SendMethods.Normalize(null) == "qr" && SendMethods.Normalize("web") == "qr" && SendMethods.Normalize("assisted") == "assisted" && SendMethods.Normalize("cloud") == "cloud");
			Check("full: an official send that is running / paused / at a limit is open; finished / stopped / none is not",
				SendMethods.IsOpen("running") && SendMethods.IsOpen("paused") && SendMethods.IsOpen("limit") && !SendMethods.IsOpen("finished") && !SendMethods.IsOpen("stopped") && !SendMethods.IsOpen(null));
			Check("full: one send at a time across the ways",
				SendMethods.StartBlock("cloud", true, null) == SendMethods.BlockQrSending
				&& SendMethods.StartBlock("assisted", false, "paused") == SendMethods.BlockOfficialOpen
				&& SendMethods.StartBlock("qr", false, "running") == SendMethods.BlockOfficialOpen
				&& SendMethods.StartBlock("cloud", false, "finished") == "" && SendMethods.StartBlock("qr", false, null) == "");
			bool fullAlways = true, storeSame = true;
			foreach (bool key in new[] { false, true })
			{
				foreach (bool trial in new[] { false, true })
				{
					fullAlways &= SendMethods.OfficialSendAllowed(false, key, trial);
					storeSame &= SendMethods.OfficialSendAllowed(true, key, trial) == YajesStoreRule(key, trial);
				}
			}
			Check("full: the Store lock (no sending after the trial without a key) is NOT applied to the full edition", fullAlways);
			Check("the rule table still equals the Store edition's own rule for the Store case", storeSame);
			Check("full: per-person gate (opt-out wins, then cooldown)",
				SendMethods.ItemGate(true, true) == "optout" && SendMethods.ItemGate(false, true) == "recent" && SendMethods.ItemGate(false, false) == ""
				&& SendMethods.GatedStatus("optout") == "optout" && SendMethods.GatedStatus("recent") == "skipped");
			Check("full: a Cloud item that may have reached Meta counts as messaged", SendMethods.MayHaveReachedMeta("opened", true) && SendMethods.MayHaveReachedMeta("sent", true) && !SendMethods.MayHaveReachedMeta("opened", false) && !SendMethods.MayHaveReachedMeta("pending", true));

			// Method switch mid-campaign: a QR campaign to 6 people sends 3 and is stopped; the user switches the Send screen to
			// Cloud API, then back to QR. The Safety Center cooldown is the one record of who was messaged (QR records each
			// confirmed send, the official ways too) and every way skips it. Nobody may get the message twice.
			{
				string[] people = { "966500000001", "966500000002", "966500000003", "966500000004", "966500000005", "966500000006" };
				Dictionary<string, int> got = people.ToDictionary(p => p, p => 0);
				HashSet<string> ledger = new HashSet<string>();
				bool qrRunning = true;
				string official = null;
				// QR sends 3 (RunSingle: SendGuardInCooldown before, SendGuardRecord after each confirmed send).
				foreach (string phone in people.Take(3)) { if (!ledger.Contains(phone)) { got[phone]++; ledger.Add(phone); } }
				// The user switches to Cloud API while QR is still running: refused, nothing sent.
				string blocked = SendMethods.StartBlock("cloud", qrRunning, official);
				Check("switch: Cloud API refused while the QR campaign runs or is paused", blocked == SendMethods.BlockQrSending);
				qrRunning = false; // Stop.
				Check("switch: Cloud API can start once the QR campaign stopped", SendMethods.StartBlock("cloud", qrRunning, official) == "");
				// Plan (StoreLogic.Plan) and drop the cooldown (FullDropRecent) for the same audience.
				StorePlan plan = StoreLogic.Plan(people.Select(p => P(p, optIn: true)), false);
				int recent = plan.Send.RemoveAll(r => ledger.Contains(r.Phone));
				Check("switch: the Cloud plan skips the 3 people QR already sent", recent == 3 && plan.Send.Count == 3, recent + "/" + plan.Send.Count);
				official = "running";
				Check("switch: QR refused while the Cloud API send is open", SendMethods.StartBlock("qr", false, official) == SendMethods.BlockOfficialOpen);
				string[] statuses = plan.Send.Select(r => "pending").ToArray();
				for (int i; (i = StoreLogic.NextToSend(statuses, 0, true)) >= 0;)
				{
					string phone = plan.Send[i].Phone;
					if (SendMethods.ItemGate(false, ledger.Contains(phone)).Length > 0) { statuses[i] = "skipped"; continue; }
					statuses[i] = "opened";
					got[phone]++;
					statuses[i] = "sent";
					ledger.Add(phone); // FullRecordOfficialSend
					if (i == 0) { official = "paused"; } // a fatal error pauses it mid-way ...
					if (i == 0) { Check("switch: a paused Cloud send still blocks QR", SendMethods.StartBlock("qr", false, official) == SendMethods.BlockOfficialOpen); official = "running"; }
				}
				official = "finished";
				// Back to QR for everyone: every person is in the cooldown, nothing goes out.
				foreach (string phone in people) { if (SendMethods.StartBlock("qr", false, official) == "" && !ledger.Contains(phone)) got[phone]++; }
				Check("switch QR -> Cloud API -> QR: every person got the message exactly once", got.Values.All(n => n == 1), string.Join(",", got.Values));
			}

			// Crash replay on the Cloud path in the full edition: the app is killed during request k of 7; on restart the
			// in-flight person is recovered as "not confirmed" (never re-sent by Continue) AND recorded in the cooldown, so a QR
			// campaign to the same people afterwards does not send to them either.
			for (int killAt = 0; killAt <= 7; killAt++)
			{
				int[] sends = new int[7];
				HashSet<int> ledger = new HashSet<int>();
				string[] memory = Enumerable.Repeat("pending", 7).ToArray();
				string[] disk = (string[])memory.Clone();
				bool killed = false;
				for (int step = 0; ; step++)
				{
					int i = StoreLogic.NextToSend(memory, 0, true);
					if (i < 0) { disk = (string[])memory.Clone(); break; }
					memory[i] = "opened";
					disk = (string[])memory.Clone(); // saved before the request
					sends[i]++;
					if (step == killAt) { killed = true; break; }
					memory[i] = "sent";
					ledger.Add(i); // FullRecordOfficialSend after the confirmed answer
					disk = (string[])memory.Clone();
				}
				// Restart (StoreStartBackground): FullRecordInFlight, then StoreRecoverInFlight.
				for (int i = 0; i < 7; i++) if (SendMethods.MayHaveReachedMeta(disk[i], true)) ledger.Add(i);
				string[] reloaded = disk.Select(st => StoreLogic.RecoverStatus(st, true)).ToArray();
				if (killed)
				{
					for (int i; (i = StoreLogic.NextToSend(reloaded, 0, true)) >= 0;)
					{
						if (SendMethods.ItemGate(false, ledger.Contains(i)).Length > 0) { reloaded[i] = "skipped"; continue; }
						reloaded[i] = "sent"; sends[i]++; ledger.Add(i);
					}
				}
				// Then a QR campaign to the same 7 (RunSingle skips the cooldown).
				for (int i = 0; i < 7; i++) if (!ledger.Contains(i)) { sends[i]++; ledger.Add(i); }
				Check("full: kill during Cloud request " + (killAt + 1) + " of 7, Continue, then a QR campaign: everyone exactly once", sends.All(n => n == 1), string.Join(",", sends));
			}

			// Opt-out honoured on all three paths, with the real opt-out list (SendExclusions): a STOP reply that arrives in the
			// middle of a send (the inbox records it) stops the rest of that send for that person, whatever the way.
			{
				string[] people = { "966500000011", "966500000012", "966500000013", "966500000014" };
				List<string> blockList = new List<string> { "0500000012" }; // block list, written the local way
				HashSet<string> optOuts = new HashSet<string>();
				SendExclusions Exclusions() => new SendExclusions(blockList, optOuts, "966", true);
				foreach (string way in new[] { "qr", "assisted", "cloud" })
				{
					optOuts.Clear();
					List<string> sentTo = new List<string>();
					for (int i = 0; i < people.Length; i++)
					{
						if (i == 1)
						{
							// After the first person: 966500000014 replies "إلغاء" (stop) - the inbox puts every key of the number on the list.
							foreach (string key in OptOutKeys.Candidates("+966 50 000 0014", "966", true)) optOuts.Add(key);
						}
						bool excluded = Exclusions().Excludes(people[i]);
						// QR: RunSingle asks SendExclusionsCurrent().Reason before each person; assisted / Cloud: FullItemGate.
						bool skip = way == "qr" ? excluded : SendMethods.ItemGate(excluded, false) == SendMethods.GateOptOut;
						if (!skip) sentTo.Add(people[i]);
					}
					Check("opt-out on the " + way + " way: block list and a STOP received mid-send are both honoured", sentTo.SequenceEqual(new[] { "966500000011", "966500000013" }), string.Join(",", sentTo));
				}
				StorePlan withOut = StoreLogic.Plan(people.Select(p => P(p, optIn: true, optOut: Exclusions().Excludes(p))), false);
				Check("opt-out at planning: the official plan leaves out blocked / opted-out people", withOut.Send.Count == 2 && withOut.OptedOut == 2, withOut.Send.Count + "/" + withOut.OptedOut);
			}

			// The wiring in the app source (the pure rules above are what it calls).
			string start = Method(storeCs, "private object StoreSessionStart(JObject payload)");
			Check("full: official start refuses while QR sends, before anything is planned", Regex.IsMatch(start, @"#if !STORE_EDITION\s*//[^\n]*\n\s*FullThrowIfQrSending\(\);\s*#endif\s*StoreThrowIfSendLocked\(\);"));
			Check("full: official start drops the cooldown right after planning", Regex.IsMatch(start, @"StorePlan plan = StorePlanFor\(payload\);\s*#if !STORE_EDITION\s*int recent = FullDropRecent\(plan\);\s*#endif"));
			Check("full: Continue of an official send refuses while QR sends", Regex.IsMatch(Method(storeCs, "private WebCommandResult StoreSessionResume()"), @"#if !STORE_EDITION\s*FullThrowIfQrSending\(\);\s*#endif"));
			string loop = Method(storeCs, "private async void StoreCloudRun()");
			int gate = loop.IndexOf("FullItemGate(item)", StringComparison.Ordinal);
			int markOpened = loop.IndexOf("item.Status = \"opened\";", StringComparison.Ordinal);
			int req = loop.IndexOf("CloudApiClient.SendAsync(", StringComparison.Ordinal);
			Check("full: Cloud loop checks opt-out / cooldown before marking and requesting each person", gate > 0 && gate < markOpened && markOpened < req);
			Check("full: Cloud loop records each confirmed send and every in-flight item", loop.IndexOf("FullRecordOfficialSend(item.Phone, item.Name);", StringComparison.Ordinal) > req
				&& Regex.IsMatch(loop, @"finally\s*\{\s*//[^\n]*\n#if !STORE_EDITION\s*FullRecordInFlight\(session\);\s*#endif\s*foreach"));
			string open = Method(storeCs, "private WebCommandResult StoreSessionOpen(JObject payload)");
			int openGate = open.IndexOf("FullItemGate(item)", StringComparison.Ordinal);
			int launch = open.IndexOf("Process.Start(", StringComparison.Ordinal);
			Check("full: assisted send checks opt-out / cooldown before the chat is opened", openGate > 0 && openGate < launch);
			Check("full: an assisted person marked sent is recorded for the cooldown", Method(storeCs, "private WebCommandResult StoreSessionMark(JObject payload)").Contains("FullRecordOfficialSend(item.Phone, item.Name);"));
			Check("full: the official audience also uses the QR engine's opt-out list", Method(storeCs, "private List<StoreRecipient> StoreAudience(JObject audience)").Contains("|| FullExcluded(") && Method(storeCs, "private List<StoreRecipient> StoreAudience(JObject audience)").Contains("case \"picker\":"));
			string background = Method(storeCs, "private void StoreStartBackground()");
			Check("full: start-up records the in-flight Cloud item before recovering it", background.IndexOf("FullRecordInFlight(session);", StringComparison.Ordinal) > 0
				&& background.IndexOf("FullRecordInFlight(session);", StringComparison.Ordinal) < background.IndexOf("StoreRecoverInFlight(session)", StringComparison.Ordinal));
			string bg = ReadSrc("YajesPlus/YajesForm.Background.cs");
			Check("full: the full edition runs the official send recovery at start", Regex.IsMatch(Method(bg, "private void StartBackgroundServices()"), @"RefreshInterruptedCampaigns\(\);\s*#if !STORE_EDITION[\s\S]*?StoreStartBackground\(\);[\s\S]*?#endif"));
			Check("full: QR campaign start, resume and due schedules wait for an open official send",
				Regex.IsMatch(Method(ReadSrc("YajesPlus/YajesForm.Campaign.cs"), "private WebCommandResult CampaignStart(JObject payload)"), @"#if !STORE_EDITION\s*//[^\n]*\n\s*FullThrowIfOfficialOpen\(\);")
				&& Regex.IsMatch(Method(ReadSrc("YajesPlus/YajesForm.SendQueue.cs"), "private WebCommandResult ResumeQueuedCampaign(string id)"), @"#if !STORE_EDITION\s*FullThrowIfOfficialOpen\(\);")
				&& ReadSrc("YajesPlus/YajesForm.Schedules.cs").Contains("|| FullOfficialSendOpen()"));
			string runSingle = ReadSrc("YajesPlus/RunSingle.cs");
			Check("QR engine (unchanged) still checks the opt-out list and the cooldown before each person", runSingle.Contains("YajesForm.SendExclusionsCurrent().Reason(item.number)") && runSingle.Contains("waSenderForm.SendGuardInCooldown(item.number)"));
			string bridgeCs = ReadSrc("YajesPlus/YajesForm.WebBridge.cs");
			Check("full: store.* commands reach the official ways only outside the Store edition", Regex.IsMatch(bridgeCs, @"#if !STORE_EDITION[\s\S]{0,300}if \(type\.StartsWith\(""store\."", StringComparison\.Ordinal\)\)\s*\{\s*return ExecuteFullOfficialCommand\(type, payload\);\s*\}\s*#endif"));
			Check("full: the Store edition keeps its own unlock rule; the full edition uses the full rule", Regex.IsMatch(storeCs, @"#if STORE_EDITION\s*private static bool StoreUnlocked => StoreKeyActive \|\| TrialLogic\.StoreNoDailyCap\(StoreKeyActive, TrialClock\.Active\);\s*#else[\s\S]*?private static bool StoreUnlocked => SendMethods\.OfficialSendAllowed\(false, StoreKeyActive, TrialClock\.Active\);\s*#endif"));
			Check("the Store edition compiles none of the full edition's send-way code", StoreCompiledTokens(fullCs).Count == 0 && StoreCompiledTokens(rulesCs).Count == 0
				&& fullCs.TrimStart().StartsWith("#if !STORE_EDITION", StringComparison.Ordinal) && rulesCs.TrimStart().StartsWith("#if !STORE_EDITION", StringComparison.Ordinal));
			string page = ReadSrc("YajesPlus/WebUI/send-methods.js");
			List<string> pageCommands = Regex.Matches(page, "bridge\\(\\)\\.send\\(\\s*\"([A-Za-z0-9_.\\-]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
			Check("full Send screen: the official ways only use store.* commands", pageCommands.Count >= 6 && pageCommands.All(c => c.StartsWith("store.", StringComparison.Ordinal)), string.Join(",", pageCommands));
			string csprojText = ReadSrc("YajesPlus.csproj");
			Check("the Store package never ships the full Send screen's script (only store.* WebUI files)", Regex.IsMatch(csprojText, @"<WebUiFile Include=""YajesPlus\\WebUI\\store\.html;[^""]*"" Condition=""'\$\(StoreEdition\)' == 'true'"" />") && !Regex.Match(csprojText, @"<WebUiFile Include=""YajesPlus\\WebUI\\store\.html;[^""]*""").Value.Contains("send-methods"));
		}

		// ---- Cloud API answers ------------------------------------------------------------------------------------
		{
			CloudSendResult ok = StoreLogic.ParseSendResponse(200, "{\"messaging_product\":\"whatsapp\",\"contacts\":[{\"input\":\"966501234567\",\"wa_id\":\"966501234567\"}],\"messages\":[{\"id\":\"wamid.ABC\"}]}", false);
			Check("accepted message gives its id", ok.Ok && ok.MessageId == "wamid.ABC");
			CloudSendResult token = StoreLogic.ParseSendResponse(401, "{\"error\":{\"message\":\"Error validating access token\",\"type\":\"OAuthException\",\"code\":190}}", false);
			Check("bad token stops the run", !token.Ok && token.Fatal && token.ErrorCode == 190 && token.Error.Contains("token"), token.Error);
			CloudSendResult window = StoreLogic.ParseSendResponse(400, "{\"error\":{\"message\":\"Re-engagement message\",\"code\":131047}}", true);
			Check("24-hour window error is per person (run continues), in Arabic", !window.Ok && !window.Fatal && window.Error.Contains("24"), window.Error);
			CloudSendResult limit = StoreLogic.ParseSendResponse(429, "{\"error\":{\"message\":\"rate\",\"code\":130429}}", false);
			Check("rate limit pauses the run", limit.Fatal);
			CloudSendResult offline = StoreLogic.ParseSendResponse(0, "", false);
			Check("no connection is a plain message", !offline.Ok && offline.Error.Contains("internet"), offline.Error);
			CloudSendResult garbage = StoreLogic.ParseSendResponse(500, "<html>", false);
			Check("a broken answer is an error, never a success", !garbage.Ok);
			Check("200 without a message id is not a success", !StoreLogic.ParseSendResponse(200, "{}", false).Ok);
		}

		// ---- the Store edition gates in the app source -------------------------------------------------------------
		{
			string root = Root();
			string Read(string relative) => File.ReadAllText(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
			string edition = Read("YajesPlus/Store/Edition.cs");
			Check("Edition.Store comes from STORE_EDITION only", Regex.IsMatch(edition, @"#if STORE_EDITION\s+public const bool Store = true;\s+#else\s+public const bool Store = false;\s+#endif"));
			string csproj = Read("YajesPlus.csproj");
			Check("csproj defines STORE_EDITION only for -p:StoreEdition=true", Regex.IsMatch(csproj, @"<PropertyGroup Condition=""'\$\(StoreEdition\)' == 'true'"">\s*<DefineConstants>\$\(DefineConstants\);STORE_EDITION</DefineConstants>"));
			foreach (string asset in new[] { "wa\\wppconnect-wa.js", "wa\\wa-bridge.js", "wa\\wa-probe.js", "chatTemplate.csv", "ScheduleChecker.exe" })
			{
				Match line = Regex.Match(csproj, "<None Include=\"[^\"]*\" Link=\"" + Regex.Escape(asset) + "\"[^>]*>");
				Check("Store edition leaves out " + asset, line.Success && line.Value.Contains("'$(StoreEdition)' != 'true'"), line.Value);
			}
			Check("Store edition leaves out wapi.js", csproj.Contains("<Content Include=\"assets\\wapi.js\" Condition=\"'$(StoreEdition)' != 'true'\">"));
			Check("WhatsApp Web never loads in the Store edition (MainUC.InitBrowser)", Regex.IsMatch(Body(Read("YajesPlus/MainUC.cs"), "public async void InitBrowser()"), @"^public async void InitBrowser\(\)\s*\{\s*if \(Edition\.Store\)\s*\{[^}]*return;"));
			Check("ChromeDriver is refused in the Store edition", Regex.IsMatch(Body(Read("YajesPlus/ChromeDriverProvisioner.cs"), "public static string EnsureDriverFolder()"), @"\{\s*if \(Edition\.Store\)\s*\{[^}]*throw new InvalidOperationException"));
			string maps = Read("YajesPlus/GoogleMaps/MapsEngineSetup.cs");
			Check("the Maps engine is never downloaded in the Store edition", Body(maps, "public static bool CanDownload").Contains("!Edition.Store &&") && Regex.IsMatch(Body(maps, "public static MapsEngineResult EnsureReady("), @"if \(Edition\.Store\)\s*\{[^}]*return new MapsEngineResult \{ Error"));
			string program = Read("YajesPlus/Program.cs");
			Check("Maps command lines are refused first in the Store edition", program.IndexOf("if (Edition.Store && MapsCommandLine.Handles(args))", StringComparison.Ordinal) >= 0
				&& program.IndexOf("if (Edition.Store && MapsCommandLine.Handles(args))", StringComparison.Ordinal) < program.IndexOf("if (MapsCommandLine.Handles(args))", StringComparison.Ordinal));
			Check("no ChromeDriver provisioning at start in the Store edition", Regex.IsMatch(program, @"if \(!Edition\.Store\)\s*\{\s*//[^\n]*\n\s*System\.Threading\.Tasks\.Task\.Run\(delegate\s*\{\s*try\s*\{\s*ChromeDriverProvisioner\.EnsureDriverFolder\(\);"));
			string bridge = Read("YajesPlus/YajesForm.WebBridge.cs");
			Check("every bridge command passes the Store gate first", Regex.IsMatch(Body(bridge, "private WebCommandResult ExecuteWebCommand("), @"\{\s*if \(Edition\.Store\)\s*\{[\s\S]*?if \(!StoreAllows\(type\)\)\s*\{\s*throw new InvalidOperationException"));
			Check("no WhatsApp Web auto-connect in the Store edition", Regex.IsMatch(Body(bridge, "private async void InitializeWebShell()"), @"await webShell\.InitializeAsync\(\);\s*if \(Edition\.Store\)\s*\{[^}]*return;"));
			Check("no tool window opens in the Store edition", Regex.IsMatch(Body(Read("YajesPlus/YajesForm.cs"), "private void OpenToolById(string toolId)"), @"\{\s*if \(Edition\.Store\)\s*\{[^}]*return;"));
			Check("no inbox / auto-reply / broadcast engine in the Store edition", Regex.IsMatch(Body(Read("YajesPlus/YajesForm.Background.cs"), "private void StartBackgroundServices()"), @"if \(Edition\.Store\)\s*\{[^}]*StoreStartBackground\(\);\s*return;"));
			Check("the Store page replaces the full workspace", Read("YajesPlus/UI/WebShell.cs").Contains("WebUiAssets.PageUrl(Edition.Store ? \"store.html\" : \"index.html\")"));
			string store = Read("YajesPlus/YajesForm.StoreEdition.cs");
			Match allowBlock = Regex.Match(store, @"StoreAllowedCommands = new HashSet<string>\(StringComparer\.Ordinal\)\s*\{([\s\S]*?)\};");
			List<string> allowed = Regex.Matches(allowBlock.Groups[1].Value, "\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
			Check("allow list was read", allowed.Count >= 10, allowed.Count.ToString());
			string[] forbidden = { "accounts.", "account", "campaign", "maps-", "leads", "open-whatsapp", "open-tool", "auto-reply", "ai-reply", "inbox", "broadcast", "warm-up", "group", "schedules.", "number-checker", "check-links", "social-finder", "web-contacts", "save-contacts", "chat-export", "poll-results", "whatsapp-sync", "testsend", "updates.install", "google" };
			List<string> bad = allowed.Where(command => forbidden.Any(word => command.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
			Check("the allow list has no WhatsApp Web, Maps, group or Google command", bad.Count == 0, string.Join(", ", bad));
			string storeJs = Read("YajesPlus/WebUI/store.js");
			List<string> sent = Regex.Matches(storeJs, "bridge\\.send\\(\\s*\"([A-Za-z0-9_.\\-]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
			List<string> outside = sent.Where(command => !command.StartsWith("store.", StringComparison.Ordinal) && command != "ready" && !allowed.Contains(command)).ToList();
			Check("the Store page only sends allowed commands", outside.Count == 0, string.Join(", ", outside));
			Check("the Store page never builds a web.whatsapp.com page or injects a script", storeJs.IndexOf("web.whatsapp.com", StringComparison.OrdinalIgnoreCase) < 0 && storeJs.IndexOf("ExecuteScript", StringComparison.Ordinal) < 0);
			string[] words = { "bulk", "spam", "unlimited" };
			string visible = storeJs + Read("YajesPlus/WebUI/store.html") + Read("Installer/msix/Strings-store/en-US/Resources.resw");
			Check("no 'bulk', 'spam' or 'unlimited' in the Store edition texts", words.All(word => !Regex.IsMatch(visible, "\\b" + word + "\\b", RegexOptions.IgnoreCase)));
			string listing = string.Join("\n", (Read("docs/store/LISTING.md") + "\n" + Read("docs/store/REVIEWER-NOTES.md")).Split('\n').Where(line => !line.StartsWith("Paste into", StringComparison.Ordinal)));
			Check("Store listing and reviewer notes avoid bulk / mass / spam / unlimited / blast", !Regex.IsMatch(listing, @"\b(bulk|mass|spam|unlimited|blast)\b|جماعي|سبام|غير محدود", RegexOptions.IgnoreCase));
			Check("Store listing frames sending as messages to customers who agreed (EN + AR)", listing.Contains("customers who agreed") && listing.Contains("عملائك الذين وافقوا"));
			string manifest = Read("Installer/msix/Package.store.appxmanifest");
			Check("Store manifest has no unvirtualizedResources", manifest.IndexOf("unvirtualizedResources", StringComparison.Ordinal) < 0 && manifest.IndexOf("WriteVirtualization", StringComparison.Ordinal) < 0);
			Check("Store manifest declares only internetClient and runFullTrust", Regex.Matches(manifest, "Capability Name=\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).OrderBy(x => x).SequenceEqual(new[] { "internetClient", "runFullTrust" }));
		}

		// ---- "Website & support" link (Home, Help, Settings › About) -----------------------------------------------
		{
			Check("support site is https://plus.yaajes.com/", StoreLogic.SupportSite == "https://plus.yaajes.com/", StoreLogic.SupportSite);
			Check("support site passes the link rules unchanged", StoreLogic.ExternalLink(StoreLogic.SupportSite) == "https://plus.yaajes.com/", StoreLogic.ExternalLink(StoreLogic.SupportSite));
			Check("the site without a slash opens the same page", StoreLogic.ExternalLink("https://plus.yaajes.com") == "https://plus.yaajes.com/", StoreLogic.ExternalLink("https://plus.yaajes.com"));
			Check("privacy page on the site opens", StoreLogic.ExternalLink("https://plus.yaajes.com/en/privacy/") == "https://plus.yaajes.com/en/privacy/");
			Check("http is refused", StoreLogic.ExternalLink("http://plus.yaajes.com/") == "");
			Check("another host is refused", StoreLogic.ExternalLink("https://plus.yaajes.com.evil.example/") == "" && StoreLogic.ExternalLink("https://example.com/") == "");
			Check("a host hidden behind user info is refused", StoreLogic.ExternalLink("https://plus.yaajes.com@evil.example/") == "");
			Check("a non-default port is refused", StoreLogic.ExternalLink("https://plus.yaajes.com:8443/") == "");
			Check("file, javascript and program links are refused", StoreLogic.ExternalLink("file:///C:/Windows/System32/cmd.exe") == "" && StoreLogic.ExternalLink("javascript:alert(1)") == "" && StoreLogic.ExternalLink("ms-settings:") == "");
			Check("empty link is refused", StoreLogic.ExternalLink(null) == "" && StoreLogic.ExternalLink("  ") == "");
			Check("support mail is the documented address (help@yaajes.com)", StoreLogic.SupportEmail == "help@yaajes.com");
			Check("mail to the support address opens", StoreLogic.ExternalLink("mailto:help@yaajes.com") == "mailto:help@yaajes.com", StoreLogic.ExternalLink("mailto:help@yaajes.com"));
			Check("mail with a subject opens", StoreLogic.ExternalLink("mailto:help@yaajes.com?subject=Yajes%20Plus") == "mailto:help@yaajes.com?subject=Yajes%20Plus");
			Check("mail to another address is refused", StoreLogic.ExternalLink("mailto:someone@example.com") == "" && StoreLogic.ExternalLink("mailto:x@example.com?cc=help@yaajes.com") == "");
			Check("mail with an extra recipient is refused", StoreLogic.ExternalLink("mailto:help@yaajes.com?bcc=x@example.com") == "" && StoreLogic.ExternalLink("mailto:help@yaajes.com?to=x@example.com") == "");

			string root = Root();
			string Read(string relative) => File.ReadAllText(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
			string storeJs = Read("YajesPlus/WebUI/store.js");
			string storeCs = Read("YajesPlus/YajesForm.StoreEdition.cs");
			Check("Store page knows the support site", storeJs.Contains("const SUPPORT_SITE = \"https://plus.yaajes.com/\";") && storeJs.Contains("const SUPPORT_EMAIL = \"help@yaajes.com\";"));
			Check("Website & support asks the app to open the support site", Regex.IsMatch(storeJs, @"""open-site""\(\)\s*\{\s*return bridge\.send\(""store\.open-link"", \{ url: supportSite\(\) \}\);"));
			Check("Email us asks the app to open the support mail", Regex.IsMatch(storeJs, @"contact\(\)\s*\{\s*return bridge\.send\(""store\.open-link"", \{ url: ""mailto:"" \+ supportEmail\(\) \}\);"));
			Check("Website & support is named the same in Arabic and English", storeJs.Contains("\"support.title\": { ar: \"الموقع والدعم\", en: \"Website & support\" }"));
			Check("Website & support button on Home", Regex.IsMatch(storeJs, @"function homePage\(\)[\s\S]{0,1200}data-do=""open-site"" id=""st-home-support"""));
			Check("Website & support card on the Help page", storeJs.Contains("help: helpPage") && Regex.IsMatch(storeJs, @"function helpPage\(\)[\s\S]{0,700}supportCard\(""st-help-support""\)") && storeJs.Contains("\"help\", \"settings\"]"));
			Check("Website & support card in Settings next to About", Regex.IsMatch(storeJs, @"settings\.about[\s\S]{0,1500}supportCard\(""st-settings-support""\)"));
			Check("support card has Open the website and Email us", Regex.IsMatch(storeJs, @"function supportCard\(id\)[\s\S]{0,800}data-do=""open-site""[\s\S]{0,300}data-do=""contact"""));
			Check("the app gives the page the support site and mail", storeCs.Contains("support = new { site = StoreLogic.SupportSite, email = StoreLogic.SupportEmail }"));
			Check("store.open-link goes through the link rules", Regex.IsMatch(Body(storeCs, "private WebCommandResult StoreOpenLink(JObject payload)"), @"string target = StoreLogic\.ExternalLink\(payload\.Value<string>\(""url""\)\);\s*if \(target\.Length == 0\)\s*\{\s*throw"));
			Check("store.open-link is a Store command", storeCs.Contains("case \"store.open-link\":"));

			// 1.0.31 (owner, 27 Dec 2026): no shop link and no price anywhere in the Store edition. Automatic 3-day full trial,
			// then sending is locked until an activation key is entered (from the developer, via the contact links).
			Regex purchase = new Regex(@"p106995588|/-/p\d+|\bprice\b|\bSAR\b|ريال|سعر|\bstore\.yaajes|salla|zid\.sa", RegexOptions.IgnoreCase);
			foreach (KeyValuePair<string, string> item in new[] { new KeyValuePair<string, string>("store.js", storeJs), new KeyValuePair<string, string>("store.html", Read("YajesPlus/WebUI/store.html")), new KeyValuePair<string, string>("StoreLogic.cs", Read("YajesPlus/Store/StoreLogic.cs")), new KeyValuePair<string, string>("YajesForm.StoreEdition.cs", storeCs), new KeyValuePair<string, string>("docs/store/LISTING.md", Read("docs/store/LISTING.md")), new KeyValuePair<string, string>("docs/store/REVIEWER-NOTES.md", Read("docs/store/REVIEWER-NOTES.md")) })
			{
				List<string> found = purchase.Matches(item.Value).Cast<Match>().Select(m => m.Value).Distinct().ToList();
				Check("no shop link or price in " + item.Key, found.Count == 0, string.Join(", ", found));
			}
			Check("Enter activation key stays (for people who already have a key), with no link beside it", storeJs.Contains("\"allow.unlock\": { ar: \"إدخال مفتاح التفعيل\", en: \"Enter activation key\" }") && !storeJs.Contains("buy-key"));

			// 1.0.31: the Store package carries no WhatsApp Web automation code at all (certification): no vendor
			// WPPHelper.dll, no wa-js inside YajesPlus.exe, none of the full workspace's WhatsApp Web screens.
			string csproj = Read("YajesPlus.csproj");
			Check("WPPHelper.dll is referenced only outside the Store edition", Regex.IsMatch(csproj, @"<Reference Include=""WPPHelper"" Condition=""'\$\(StoreEdition\)' != 'true'"">"));
			string stub = Read("YajesPlus/Store/WaWebUnavailable.g.cs");
			Check("the Store edition's WPPHelper stand-in compiles only with STORE_EDITION", stub.Contains("#if STORE_EDITION") && stub.TrimEnd().EndsWith("#endif"));
			Check("the stand-in has the vendor classes", new[] { "public class WaPageHelper", "public class WAPIHelper", "public static class InjectJavaScript", "public class Utils" }.All(stub.Contains));
			Check("1.0.34: the stand-in for WPPHelper has a neutral class name; the source reaches it through an alias (no vendor name in the exe)", stub.Contains("global using WPPHelper = global::WASender.WaPageHelper;") && !stub.Contains("class WPPHelper"));
			int methods = Regex.Matches(stub, @"\) \{ [^\n]*\}").Count;
			int throwing = Regex.Matches(stub, @"\) \{ [^\n]*throw new global::System\.NotSupportedException\(global::YajesPlus\.Store\.WaWebUnavailable\.Message\); \}").Count;
			int ctors = Regex.Matches(stub, @"public (WaPageHelper|WAPIHelper|Utils)\(\) \{ \}").Count;
			Check("every stand-in method throws (nothing of WhatsApp Web can run)", methods > 100 && methods == throwing + ctors, methods + " methods, " + throwing + " throw, " + ctors + " constructors");
			Check("the stand-in carries no script or WhatsApp Web address", !Regex.IsMatch(stub, @"web\.whatsapp|wa-js|wppconnect", RegexOptions.IgnoreCase));
			string resources = Read("Properties/Resources.resx");
			Check("wa-js is not in Properties/Resources.resx (embedded in both editions)", resources.IndexOf("wppconnect", StringComparison.OrdinalIgnoreCase) < 0 && resources.IndexOf("wa-js", StringComparison.OrdinalIgnoreCase) < 0);
			Check("wa-js resource (Properties/WaJs.resx) is left out of the Store edition", csproj.Contains("<EmbeddedResource Remove=\"Properties\\WaJs.resx\" Condition=\"'$(StoreEdition)' == 'true'\" />") && Read("Properties/WaJs.resx").Contains("<data name=\"wppconnect\""));
			Check("Resources.wppconnect does not exist in the Store edition", Regex.IsMatch(Read("Properties/Resources.Designer.cs"), @"#if !STORE_EDITION\s+public static string wppconnect => new ResourceManager\(""YajesPlus\.Properties\.WaJs""[^\n]*\s+#endif"));
			Match storeUi = Regex.Match(csproj, @"<WebUiFile Include=""([^""]+)"" Condition=""'\$\(StoreEdition\)' == 'true'"" />");
			List<string> storeUiFiles = storeUi.Success ? storeUi.Groups[1].Value.Split(';').Select(f => f.Replace('\\', '/')).ToList() : new List<string>();
			Check("Store package Web UI is an explicit file list", storeUi.Success && storeUiFiles.Contains("YajesPlus/WebUI/store.html") && storeUiFiles.All(f => f != "YajesPlus/WebUI/**/*"), storeUi.Value);
			string[] notInStore = { "index.html", "app.js", "shell.js", "i18n.js", "pages/", "vendor/", "p0.js", "contacts-plus.js", "i18n-runner.js", "lead-query.js" };
			List<string> leaked = storeUiFiles.Where(f => notInStore.Any(n => f.EndsWith("/WebUI/" + n, StringComparison.Ordinal) || f.Contains("/WebUI/" + n))).ToList();
			Check("Store package Web UI has none of the full workspace screens", leaked.Count == 0, string.Join(", ", leaked));
			Check("Store fonts are copied to WebUI\\fonts (store.css loads fonts/Cairo-*.woff2)", csproj.Contains("<StoreWebUiFont Include=\"YajesPlus\\WebUI\\fonts\\*\" Condition=\"'$(StoreEdition)' == 'true'\" />") && csproj.Contains("DestinationFolder=\"$(OutputPath)WebUI\\fonts\"") && Read("YajesPlus/WebUI/store.css").Contains("url(\"fonts/Cairo-Regular.woff2\")"));
			Regex automationText = new Regex(@"web\.whatsapp|wa-js|wppconnect|WPPHelper|WhatsApp\s*Web|\bunofficial\b|maps\.google|\bbulk\b|\bspam\b|\bunlimited\b|\bblast\b|\bmass\b", RegexOptions.IgnoreCase);
			foreach (string file in storeUiFiles.Where(f => !f.Contains("*") && Regex.IsMatch(f, @"\.(html|js|css)$")))
			{
				List<string> hits = automationText.Matches(Read(file)).Cast<Match>().Select(m => m.Value).Distinct().ToList();
				Check("Store package file " + file.Substring("YajesPlus/WebUI/".Length) + " has no WhatsApp Web / automation / bulk wording", hits.Count == 0, string.Join(", ", hits));
			}

			// Nothing the Store edition shows or ships as text talks about QR codes, WhatsApp Web, unofficial clients,
			// Google Maps (scraping) or getting more / full features outside the Store (Microsoft Store policy).
			Regex forbiddenWords = new Regex(@"\bQR\b|WhatsApp\s*Web|واتساب\s*ويب|unofficial|غير\s*رسمي|Google\s*Maps|\bMaps\b|خرائط|scrap|full\s*version|النسخة\s*الكاملة|more\s*features|ميزات\s*أكثر", RegexOptions.IgnoreCase);
			var shipped = new List<KeyValuePair<string, string>>
			{
				new KeyValuePair<string, string>("store.js", storeJs),
				new KeyValuePair<string, string>("store.html", Read("YajesPlus/WebUI/store.html")),
				new KeyValuePair<string, string>("store.css", Read("YajesPlus/WebUI/store.css")),
				new KeyValuePair<string, string>("Strings-store en-US", Read("Installer/msix/Strings-store/en-US/Resources.resw")),
				new KeyValuePair<string, string>("Strings-store ar-SA", Read("Installer/msix/Strings-store/ar-SA/Resources.resw")),
				new KeyValuePair<string, string>("Package.store.appxmanifest", Read("Installer/msix/Package.store.appxmanifest")),
				new KeyValuePair<string, string>("docs/store/LISTING.md", Read("docs/store/LISTING.md"))
			};
			// Texts the app itself shows in the Store edition: string literals (not comments) of its own C# files.
			foreach (string file in new[] { "YajesPlus/YajesForm.StoreEdition.cs", "YajesPlus/Store/StoreLogic.cs", "YajesPlus/Store/StoreData.cs" })
			{
				string code = string.Join("\n", Read(file).Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
				string literals = string.Join("\n", Regex.Matches(code, "\"(?:[^\"\\\\\\n]|\\\\.)*\"").Cast<Match>().Select(m => m.Value));
				shipped.Add(new KeyValuePair<string, string>(file + " (strings)", literals));
			}
			foreach (KeyValuePair<string, string> item in shipped)
			{
				List<string> found = forbiddenWords.Matches(item.Value).Cast<Match>().Select(m => m.Value).Distinct().ToList();
				Check("no QR / WhatsApp Web / unofficial / Maps / full-version wording in " + item.Key, found.Count == 0, string.Join(", ", found));
			}
			// 1.0.34: nothing the Store edition COMPILES names WhatsApp Web automation, QR sign-in or bulk / unlimited sending,
			// not even code it never runs: every such text and name of the shared source sits in an #else / #if !STORE_EDITION
			// branch, and the Store edition ships its own trimmed language tables. Installer/msix/test-store-msix.ps1 checks
			// the same words in the built YajesPlus.exe and languages of the installed package.
			Regex storeWords = new Regex(@"web\.whatsapp|wa-js|wppconnect|whats\s*app\s*web|واتساب ويب|scan the QR|QR code|رمز QR|unlimited|غير محدود|bulk|unofficial|maps\.google|spam|blast|\bmass\b", RegexOptions.IgnoreCase);
			Regex storeWordsCase = new Regex(@"\bWPP(?!Helper\b)|\bQR\b");
			List<string> sourceHits = new List<string>();
			string[] appFolders = Directory.GetDirectories(root).Where(d => Path.GetFileName(d).StartsWith("YajesPlus", StringComparison.Ordinal) || Path.GetFileName(d) == "Properties" || Path.GetFileName(d) == "Security").ToArray();
			int scannedFiles = 0;
			foreach (string file in appFolders.SelectMany(d => Directory.GetFiles(d, "*.cs", SearchOption.AllDirectories)))
			{
				scannedFiles++;
				string rel = file.Substring(root.Length + 1).Replace('\\', '/');
				foreach (string token in StoreCompiledTokens(File.ReadAllText(file)))
				{
					Match m = storeWords.Match(token);
					if (!m.Success)
					{
						m = storeWordsCase.Match(token);
					}
					if (m.Success)
					{
						sourceHits.Add(rel + ": " + (token.Length > 70 ? token.Substring(0, 70) + "..." : token));
					}
				}
			}
			Check("the Store edition compiles no WhatsApp Web / QR / bulk / unlimited text or name (" + scannedFiles + " files)", scannedFiles > 200 && sourceHits.Count == 0, string.Join(" | ", sourceHits.Take(12)));
			Check("the scanner sees what it must (self-test: an active literal is found, #else and comments are not)",
				StoreCompiledTokens("#if STORE_EDITION\nx = \"ok\";\n#else\nx = \"WhatsApp Web\";\n#endif\n// scan the QR code\ny = \"Bulk send\";").Count(tk => storeWords.IsMatch(tk)) == 1
				&& StoreCompiledTokens("#if !STORE_EDITION\nz = \"unlimited\";\n#endif\nchar c = '\"'; s = @\"a \"\"b\"\" QR code\";").Count(tk => storeWords.IsMatch(tk)) == 1);
			Check("the regular (MSI) build keeps languages/*.json; the Store build ships Installer/store/languages instead",
				csproj.Contains("<Content Include=\"languages\\**\" Condition=\"'$(StoreEdition)' != 'true'\">")
				&& csproj.Contains("<Content Include=\"Installer\\store\\languages\\*.json\" Condition=\"'$(StoreEdition)' == 'true'\">")
				&& csproj.Contains("<Link>languages\\%(Filename)%(Extension)</Link>"));
			foreach (string lang in new[] { "English", "Arabic" })
			{
				JArray full = JArray.Parse(Read("languages/" + lang + ".json"));
				JArray store = JArray.Parse(Read("Installer/store/languages/" + lang + ".json"));
				HashSet<string> fullEntries = new HashSet<string>(full.Select(e => (string)e["name"] + "\u0001" + (string)e["value"]));
				List<string> changed = store.Where(e => !fullEntries.Contains((string)e["name"] + "\u0001" + (string)e["value"])).Select(e => (string)e["name"]).ToList();
				List<string> words = store.Where(e => storeWords.IsMatch((string)e["name"] + " " + (string)e["value"]) || storeWordsCase.IsMatch((string)e["name"] + " " + (string)e["value"])).Select(e => (string)e["name"]).ToList();
				Check("Store " + lang + ".json: every entry is the full table's entry, unchanged", store.Count > 250 && store.Count < full.Count && changed.Count == 0, store.Count + "/" + full.Count + " " + string.Join(", ", changed.Take(5)));
				Check("Store " + lang + ".json: no WhatsApp Web / QR / bulk / unlimited text", words.Count == 0, string.Join(", ", words.Take(8)));
				Check("full " + lang + ".json (MSI) still has the texts the regular app shows", full.Any(e => (string)e["name"] == "Put0asunlimited") && full.Any(e => (string)e["name"] == "BulkAddGroupMembers"));
			}
			string strings = Read("YajesPlus/Strings.cs");
			Check("Strings fields that name bulk sending exist only in the regular build", Regex.IsMatch(strings, @"#if !STORE_EDITION\s+public static string BulkAddGroupMembers = GetValue\(""BulkAddGroupMembers""\);\s+#endif") && Regex.IsMatch(strings, @"#if !STORE_EDITION\s+public static string DontuseyourAccountforbulkSendingifitsbrandnew = "));
			Check("reviewer notes mention the Website & support link", Read("docs/store/REVIEWER-NOTES.md").Contains("Website & support") && Read("docs/store/REVIEWER-NOTES.md").Contains("https://plus.yaajes.com/"));
		}

		Report.Insert(0, "### Store edition tests\n\n" + passed + " passed, " + failures.Count + " failed\n\n");
		string reportPath = Environment.GetEnvironmentVariable("STORE_EDITION_TEST_REPORT");
		if (!string.IsNullOrEmpty(reportPath))
		{
			File.WriteAllText(reportPath, Report.ToString());
		}
		Console.WriteLine(Report.ToString());
		return failures.Count == 0 ? 0 : 1;
	}
}
