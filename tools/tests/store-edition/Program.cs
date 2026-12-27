using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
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
			Check("graph base uses a valid version", StoreLogic.GraphBase("v20.0") == "https://graph.facebook.com/v20.0/");
			Check("graph base refuses anything else", StoreLogic.GraphBase("../evil") == "https://graph.facebook.com/" + StoreLogic.DefaultApiVersion + "/");
			Check("Meta ids are digits", StoreLogic.IsMetaId("106540352242922") && !StoreLogic.IsMetaId("12a45") && !StoreLogic.IsMetaId("123"));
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
			Check("the stand-in has the vendor classes", new[] { "public class WPPHelper", "public class WAPIHelper", "public static class InjectJavaScript", "public class Utils" }.All(stub.Contains));
			int methods = Regex.Matches(stub, @"\) \{ [^\n]*\}").Count;
			int throwing = Regex.Matches(stub, @"\) \{ [^\n]*throw new global::System\.NotSupportedException\(global::YajesPlus\.Store\.WaWebUnavailable\.Message\); \}").Count;
			int ctors = Regex.Matches(stub, @"public (WPPHelper|WAPIHelper|Utils)\(\) \{ \}").Count;
			Check("every stand-in method throws (nothing of WhatsApp Web can run)", methods > 100 && methods == throwing + ctors, methods + " methods, " + throwing + " throw, " + ctors + " constructors");
			Check("the stand-in carries no script or WhatsApp Web address", !Regex.IsMatch(stub, @"web\.whatsapp|wa-js|wppconnect", RegexOptions.IgnoreCase));
			string resources = Read("Properties/Resources.resx");
			Check("wa-js is not in Properties/Resources.resx (embedded in both editions)", resources.IndexOf("wppconnect", StringComparison.OrdinalIgnoreCase) < 0 && resources.IndexOf("wa-js", StringComparison.OrdinalIgnoreCase) < 0);
			Check("wa-js resource (Properties/WaJs.resx) is left out of the Store edition", csproj.Contains("<EmbeddedResource Remove=\"Properties\\WaJs.resx\" Condition=\"'$(StoreEdition)' == 'true'\" />") && Read("Properties/WaJs.resx").Contains("<data name=\"wppconnect\""));
			Check("Resources.wppconnect is null in the Store edition", Regex.IsMatch(Read("Properties/Resources.Designer.cs"), @"#if STORE_EDITION\s+public static string wppconnect => null;\s+#else"));
			Match storeUi = Regex.Match(csproj, @"<WebUiFile Include=""([^""]+)"" Condition=""'\$\(StoreEdition\)' == 'true'"" />");
			List<string> storeUiFiles = storeUi.Success ? storeUi.Groups[1].Value.Split(';').Select(f => f.Replace('\\', '/')).ToList() : new List<string>();
			Check("Store package Web UI is an explicit file list", storeUi.Success && storeUiFiles.Contains("YajesPlus/WebUI/store.html") && storeUiFiles.All(f => f != "YajesPlus/WebUI/**/*"), storeUi.Value);
			string[] notInStore = { "index.html", "app.js", "shell.js", "i18n.js", "pages/", "vendor/", "p0.js", "contacts-plus.js", "i18n-runner.js", "lead-query.js" };
			List<string> leaked = storeUiFiles.Where(f => notInStore.Any(n => f.EndsWith("/WebUI/" + n, StringComparison.Ordinal) || f.Contains("/WebUI/" + n))).ToList();
			Check("Store package Web UI has none of the full workspace screens", leaked.Count == 0, string.Join(", ", leaked));
			Check("Store fonts are copied to WebUI\\fonts (store.css loads fonts/Cairo-*.ttf)", csproj.Contains("<StoreWebUiFont Include=\"YajesPlus\\WebUI\\fonts\\*\" Condition=\"'$(StoreEdition)' == 'true'\" />") && csproj.Contains("DestinationFolder=\"$(OutputPath)WebUI\\fonts\"") && Read("YajesPlus/WebUI/store.css").Contains("url(\"fonts/Cairo-Regular.ttf\")"));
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
