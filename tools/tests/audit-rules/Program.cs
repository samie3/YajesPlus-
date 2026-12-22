using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using YajesPlus;

// Tests for YajesPlus/AuditRules.cs (docs/AUDIT-2026-12-22.md). Exit code = number of failures.
internal static class Program
{
	private static int failures;
	private static int passed;

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passed++;
			Console.WriteLine("PASS " + name);
		}
		else
		{
			failures++;
			Console.WriteLine("FAIL " + name + (detail.Length > 0 ? " (" + detail + ")" : ""));
		}
	}

	private static readonly string[] RawArguments =
	{
		"text", "caption", "fileName", "file.fileName", "file.Caption", "campaign.Attach.FileName", "poll", "sendTarget", "own",
		"file.locationMessageModel.lat", "file.locationMessageModel.lng", "file.locationMessageModel.name",
		"file.locationMessageModel.address", "file.locationMessageModel.url", "file.contactMessageModel.number",
		"file.contactMessageModel.name",
	};

	private static string FindRepoFile(string relative)
	{
		string dir = System.IO.Directory.GetCurrentDirectory();
		for (int up = 0; up < 8 && dir != null; up++)
		{
			string path = System.IO.Path.Combine(dir, relative);
			if (System.IO.File.Exists(path))
			{
				return path;
			}
			dir = System.IO.Path.GetDirectoryName(dir);
		}
		return null;
	}

	/// <summary>Arguments of a call, split at top-level commas (strings and nested calls kept whole).</summary>
	private static System.Collections.Generic.List<string> CallArguments(string source, int open)
	{
		var args = new System.Collections.Generic.List<string>();
		int depth = 0;
		bool inString = false;
		var current = new StringBuilder();
		for (int i = open + 1; i < source.Length; i++)
		{
			char ch = source[i];
			if (inString)
			{
				current.Append(ch);
				if (ch == '\\')
				{
					current.Append(source[++i]);
				}
				else if (ch == '"')
				{
					inString = false;
				}
				continue;
			}
			if (ch == '"')
			{
				inString = true;
			}
			else if (ch == '(')
			{
				depth++;
			}
			else if (ch == ')')
			{
				if (depth == 0)
				{
					args.Add(current.ToString().Trim());
					return args;
				}
				depth--;
			}
			else if (ch == ',' && depth == 0)
			{
				args.Add(current.ToString().Trim());
				current.Clear();
				continue;
			}
			current.Append(ch);
		}
		return args;
	}

	private static void VendorCallsEscaped(string relative, int minimumCalls)
	{
		string path = FindRepoFile(relative);
		if (path == null)
		{
			Check("vendor calls: " + relative + " found", false, "run from the repository");
			return;
		}
		string source = System.IO.File.ReadAllText(path);
		var call = new System.Text.RegularExpressions.Regex(@"WPPHelper\.(?:[Ss]end\w*)\(");
		int calls = 0;
		var raw = new System.Collections.Generic.List<string>();
		foreach (System.Text.RegularExpressions.Match match in call.Matches(source))
		{
			calls++;
			foreach (string argument in CallArguments(source, match.Index + match.Length - 1))
			{
				string value = argument.Contains(':') && !argument.Contains('(') ? argument.Substring(argument.IndexOf(':') + 1).Trim() : argument;
				if (Array.IndexOf(RawArguments, value) >= 0)
				{
					int line = source.Substring(0, match.Index).Split('\n').Length;
					raw.Add(match.Value + value + " (line " + line + ")");
				}
			}
		}
		Check("vendor calls: " + relative + " read (" + calls + " send calls)", calls >= minimumCalls, "expected at least " + minimumCalls);
		Check("vendor calls: " + relative + " never pass raw text to a script", raw.Count == 0, string.Join("; ", raw));
	}

	private static int Main()
	{
		// Script literals: what the vendor helper puts between backticks / single quotes must stay text.
		Check("template: ${} cannot run", AuditRules.JsTemplate("${alert(1)}") == "\\${alert(1)}");
		Check("template: backtick escaped", AuditRules.JsTemplate("a`b") == "a\\`b");
		Check("template: backslash escaped first", AuditRules.JsTemplate("\\`") == "\\\\\\`");
		Check("template: lone $ kept", AuditRules.JsTemplate("cost $5") == "cost $5");
		Check("template: newline kept (template literals allow it)", AuditRules.JsTemplate("a\nb") == "a\nb");
		Check("template: CR and line separators escaped", AuditRules.JsTemplate("a\r\u2028\u2029") == "a\\r\\u2028\\u2029");
		Check("template: Arabic unchanged", AuditRules.JsTemplate("مرحبا [NAME]") == "مرحبا [NAME]");
		Check("template: null stays null", AuditRules.JsTemplate(null) == null);
		Check("quote: quote escaped", AuditRules.JsSingleQuote("it's") == "it\\'s");
		Check("quote: breakout payload neutralised", AuditRules.JsSingleQuote("x');alert(1);//") == "x\\');alert(1);//");
		Check("quote: backslash before quote", AuditRules.JsSingleQuote("\\'") == "\\\\\\'");
		Check("quote: newlines escaped", AuditRules.JsSingleQuote("a\nb\r") == "a\\nb\\r");
		Check("any quote: single quote escaped", AuditRules.JsAnyQuote("it's.pdf") == "it\\'s.pdf");
		Check("any quote: backtick escaped", AuditRules.JsAnyQuote("a`b.jpg") == "a\\`b.jpg");
		Check("any quote: ${} cannot run", AuditRules.JsAnyQuote("${alert(1)}.png") == "\\${alert(1)}.png");
		Check("any quote: lone $ kept", AuditRules.JsAnyQuote("price $5.pdf") == "price $5.pdf");
		Check("any quote: backslash first", AuditRules.JsAnyQuote("\\'") == "\\\\\\'");
		Check("any quote: line breaks escaped", AuditRules.JsAnyQuote("a\nb\r\u2028") == "a\\nb\\r\\u2028");
		Check("any quote: breakout payload neutralised", AuditRules.JsAnyQuote("x`);alert(1);//'") == "x\\`);alert(1);//\\'");
		Check("any quote: Arabic file name unchanged", AuditRules.JsAnyQuote("عرض الشتاء.pdf") == "عرض الشتاء.pdf");
		Check("any quote: null stays null", AuditRules.JsAnyQuote(null) == null);
		Check("number: plain", AuditRules.JsNumber("24.7136") == "24.7136");
		Check("number: negative", AuditRules.JsNumber(" -46.6753 ") == "-46.6753");
		Check("number: script refused", AuditRules.JsNumber("1);alert(1);(") == "null");
		Check("number: empty", AuditRules.JsNumber("") == "null");
		Check("number: NaN refused", AuditRules.JsNumber("NaN") == "null");

		// Update: what is installed is what update.json names, with its checksum.
		string sha = new string('a', 64);
		Check("sha256: 64 hex", AuditRules.IsSha256Hex(sha));
		Check("sha256: wrong length", !AuditRules.IsSha256Hex("abc"));
		Check("sha256: non hex", !AuditRules.IsSha256Hex(new string('g', 64)));
		Check("update: https allowed", AuditRules.IsAllowedDownloadUri("https://github.com/x/y.msi", out _));
		Check("update: http refused", !AuditRules.IsAllowedDownloadUri("http://example.com/y.msi", out _));
		Check("update: http loopback allowed (test feed)", AuditRules.IsAllowedDownloadUri("http://127.0.0.1:8080/y.msi", out _));
		Check("update: file url refused", !AuditRules.IsAllowedDownloadUri("file:///C:/x.msi", out _));
		string murl = "https://github.com/samie3/YajesPlus-/releases/download/v1.0.21/YajesPlus-1.0.21.msi";
		Check("update: page values equal to manifest", AuditRules.PageMatchesManifest(murl, sha.ToUpperInvariant(), murl, sha));
		Check("update: page sends nothing", AuditRules.PageMatchesManifest("", "", murl, sha));
		Check("update: other url refused", !AuditRules.PageMatchesManifest("https://evil.example/x.msi", sha, murl, sha));
		Check("update: other checksum refused", !AuditRules.PageMatchesManifest(murl, new string('b', 64), murl, sha));
		Check("update: file name from version", AuditRules.UpdateFileName("1.0.21") == "YajesPlus-1.0.21.msi");
		Check("update: file name two parts", AuditRules.UpdateFileName("1.1") == "YajesPlus-1.1.msi");
		Check("update: path in version refused", AuditRules.UpdateFileName("..\\..\\Startup\\x") == "YajesPlus-update.msi");
		Check("update: empty version", AuditRules.UpdateFileName("") == "YajesPlus-update.msi");

		// ChromeDriver: only Chrome for Testing on Google storage, and the storage checksum must match.
		Check("driver: CfT storage url", AuditRules.IsTrustedDriverUrl("https://storage.googleapis.com/chrome-for-testing-public/159.0.8154.112/win32/chromedriver-win32.zip"));
		Check("driver: CfT edgedl url", AuditRules.IsTrustedDriverUrl("https://edgedl.me.gvt1.com/edgedl/chrome/chrome-for-testing/121.0.6167.85/win32/chromedriver-win32.zip"));
		Check("driver: http refused", !AuditRules.IsTrustedDriverUrl("http://storage.googleapis.com/chrome-for-testing-public/1/win32/chromedriver-win32.zip"));
		Check("driver: other bucket refused", !AuditRules.IsTrustedDriverUrl("https://storage.googleapis.com/evil-bucket/1/win32/chromedriver-win32.zip"));
		Check("driver: other host refused", !AuditRules.IsTrustedDriverUrl("https://example.com/chrome-for-testing-public/1/win32/chromedriver-win32.zip"));
		Check("driver: other file refused", !AuditRules.IsTrustedDriverUrl("https://storage.googleapis.com/chrome-for-testing-public/1/win32/chrome-win32.zip"));
		byte[] body = Encoding.UTF8.GetBytes("zip bytes");
		byte[] md5 = MD5.HashData(body);
		string b64 = Convert.ToBase64String(md5);
		Check("driver: x-goog-hash md5 match", AuditRules.GoogHashMatches("crc32c=AAAAAA==,md5=" + b64, md5) == true);
		Check("driver: x-goog-hash md5 mismatch", AuditRules.GoogHashMatches("crc32c=AAAAAA==,md5=" + Convert.ToBase64String(new byte[16]), md5) == false);
		Check("driver: no md5 in header", AuditRules.GoogHashMatches("crc32c=AAAAAA==", md5) == null);
		Check("driver: no header", AuditRules.GoogHashMatches(null, md5) == null);

		// TLS: old versions dropped, Windows default kept.
		SecurityProtocolType old = (SecurityProtocolType)(192 | 768 | 3072);
		Check("tls: 1.0 and 1.1 removed, 1.2 kept", (int)AuditRules.HardenTls(old) == 3072);
		Check("tls: ssl3 removed", (int)AuditRules.HardenTls((SecurityProtocolType)48) == 3072);
		Check("tls: system default kept", (int)AuditRules.HardenTls((SecurityProtocolType)0) == 0);
		Check("tls: 1.3 kept", (int)AuditRules.HardenTls((SecurityProtocolType)(3072 | 12288)) == (3072 | 12288));

		// AI server address: the key goes over http only inside this PC or the local network.
		Check("ai: bare public host gets https", AuditRules.AiBaseUrlWithScheme("api.openai.com/v1") == "https://api.openai.com/v1");
		Check("ai: bare localhost gets http", AuditRules.AiBaseUrlWithScheme("localhost:11434/v1") == "http://localhost:11434/v1");
		Check("ai: bare LAN ip gets http", AuditRules.AiBaseUrlWithScheme("192.168.1.20:1234/v1") == "http://192.168.1.20:1234/v1");
		Check("ai: explicit scheme kept", AuditRules.AiBaseUrlWithScheme("http://10.0.0.5:8080/v1") == "http://10.0.0.5:8080/v1");
		Check("ai: https public allowed", AuditRules.AiBaseUrlAllowed(new Uri("https://api.openai.com/v1")));
		Check("ai: http public refused", !AuditRules.AiBaseUrlAllowed(new Uri("http://api.openai.com/v1")));
		Check("ai: http localhost allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://localhost:11434/v1")));
		Check("ai: http 127.0.0.1 allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://127.0.0.1:1234/v1")));
		Check("ai: http 172.20.x allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://172.20.3.4/v1")));
		Check("ai: http 172.32.x refused", !AuditRules.AiBaseUrlAllowed(new Uri("http://172.32.3.4/v1")));
		Check("ai: http single-label host allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://gpu-box:8080/v1")));
		Check("ai: http .local allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://ollama.local:11434/v1")));
		Check("ai: http [::1] allowed", AuditRules.AiBaseUrlAllowed(new Uri("http://[::1]:11434/v1")));

		// Incoming messages: previews are not text, only voice goes to speech-to-text.
		string preview = "/9j/" + new string('A', 400);
		Check("inbox: image uses caption", AuditRules.InboxMessageText("image", preview, "price?") == "price?");
		Check("inbox: image without caption is empty", AuditRules.InboxMessageText("image", preview, "") == "");
		Check("inbox: document uses caption", AuditRules.InboxMessageText("document", "", "invoice") == "invoice");
		Check("inbox: chat uses body", AuditRules.InboxMessageText("chat", "hello", "") == "hello");
		Check("inbox: unknown type uses body", AuditRules.InboxMessageText("", "hello", "") == "hello");
		Check("inbox: unknown type preview dropped", AuditRules.InboxMessageText("", preview, "") == "");
		Check("inbox: short text starting /9j/ kept", AuditRules.InboxMessageText("chat", "/9j/ ok", "") == "/9j/ ok");
		Check("inbox: data url preview", AuditRules.LooksLikeBase64Preview("data:image/jpeg;base64,AAAA"));
		Check("inbox: Arabic text is not a preview", !AuditRules.LooksLikeBase64Preview(new string('م', 300)));
		Check("inbox: voice note transcribed", AuditRules.InboxMayBeVoice("ptt"));
		Check("inbox: audio transcribed", AuditRules.InboxMayBeVoice("audio"));
		Check("inbox: unknown type tried (as before)", AuditRules.InboxMayBeVoice(""));
		Check("inbox: image not transcribed", !AuditRules.InboxMayBeVoice("image"));
		Check("inbox: pdf not transcribed", !AuditRules.InboxMayBeVoice("document"));
		Check("inbox: sticker not transcribed", !AuditRules.InboxMayBeVoice("sticker"));

		// Error logs: one file per error grows without end; old and surplus ones go, other logs stay.
		DateTime now = new DateTime(2026, 12, 22, 12, 0, 0);
		var files = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, DateTime>>
		{
			new("C:/logs/WebBridge_0f8fad5b-d9cb-469f-a165-70867728950e.json", now.AddDays(-1)),
			new("C:/logs/Inbox.Hook_7c9e6679-7425-40de-944b-e07fc1f90ae7.json", now.AddDays(-45)),
			new("C:/logs/maps-engine.log", now.AddDays(-400)),
			new("C:/logs/send-diagnostics.log", now.AddDays(-400)),
			new("C:/logs/notes.json", now.AddDays(-400)),
		};
		var del = AuditRules.ErrorLogsToDelete(files, now);
		Check("logs: old error log deleted", del.Contains("C:/logs/Inbox.Hook_7c9e6679-7425-40de-944b-e07fc1f90ae7.json"));
		Check("logs: recent error log kept", !del.Contains("C:/logs/WebBridge_0f8fad5b-d9cb-469f-a165-70867728950e.json"));
		Check("logs: other logs never deleted", del.Count == 1);
		var many = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, DateTime>>();
		for (int i = 0; i < 2500; i++)
		{
			many.Add(new("x/E_" + Guid.NewGuid().ToString() + ".json", now.AddMinutes(-i)));
		}
		var surplus = AuditRules.ErrorLogsToDelete(many, now);
		Check("logs: newest 2000 kept", surplus.Count == 500 && !surplus.Contains(many[0].Key) && surplus.Contains(many[2499].Key));

		// 1.0.21: the Broadcast send step and the old group path (vendor helper) never hand it raw text. Every vendor
		// send call in these files is read from the source; an argument that is a message, caption, file name, target,
		// poll, location or contact card must go through an escape helper.
		VendorCallsEscaped("YajesPlus/YajesForm.Broadcast.cs", 4);
		VendorCallsEscaped("YajesPlus/YajesForm.BroadcastReview.cs", 1);
		VendorCallsEscaped("YajesPlus/RunGroup.cs", 12);

		Console.WriteLine();
		Console.WriteLine("Audit rules: " + passed + " passed, " + failures + " failed");
		string report = Environment.GetEnvironmentVariable("AUDIT_RULES_TEST_REPORT");
		if (!string.IsNullOrEmpty(report))
		{
			System.IO.File.WriteAllText(report, "### Audit rules tests\n\n" + passed + " passed, " + failures + " failed\n");
		}
		return failures;
	}
}
