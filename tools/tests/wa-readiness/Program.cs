using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using YajesPlus;

// Simulated WhatsApp Web page: what wa-probe.js would answer at each moment, and what happens when the app loads
// wa-js or the bridge into it. Drives WaReadiness.Waiter exactly the way WaJs.EnsureDetailedAsync does.
internal sealed class FakePage
{
	public string Dom = "loading";
	public bool Loader;
	public string Wpp = "missing";
	public bool? Auth;
	public int Bridge;
	public bool ProbeFails;
	public bool DropsLibrary; // a page that loses wa-js right after it is loaded (should not be loaded forever)
	public int LibraryLoads;
	public int BridgeLoads;
	public int WppReadyAfterLooks = 1;
	private int looksSinceLoad;

	public string Probe()
	{
		if (ProbeFails) return "null";
		if (Wpp == "loading" && ++looksSinceLoad >= WppReadyAfterLooks) Wpp = "ready";
		if (Wpp == "ready" && Auth == null) Auth = Dom == "chats";
		string auth = Auth.HasValue ? (Auth.Value ? "true" : "false") : "null";
		// ExecuteScriptAsync returns the probe's JSON string JSON-encoded once more.
		string inner = "{\"v\":1,\"dom\":\"" + Dom + "\",\"loader\":" + (Loader ? "true" : "false") + ",\"wa\":\"2.3000.1\",\"wpp\":\"" + Wpp + "\",\"auth\":" + auth + ",\"main\":null,\"bridge\":" + Bridge + ",\"err\":null}";
		return Newtonsoft.Json.JsonConvert.SerializeObject(inner);
	}

	public void Act(WaAction action)
	{
		if (action == WaAction.InjectLibrary)
		{
			LibraryLoads++;
			if (DropsLibrary) return;
			Wpp = "loading";
			looksSinceLoad = 0;
		}
		else if (action == WaAction.InjectBridge)
		{
			BridgeLoads++;
			Bridge = WaReadiness.BridgeVersion;
		}
	}

	public void Reload()
	{
		Dom = "loading"; Wpp = "missing"; Bridge = 0; Auth = null; Loader = false;
	}

	public void SignIn()
	{
		Dom = "chats"; if (Wpp == "ready") Auth = true;
	}
}

internal static class Program
{
	private static readonly List<(string name, bool ok, string detail)> results = new List<(string, bool, string)>();

	private static void Check(string name, bool ok, object detail = null)
	{
		results.Add((name, ok, detail == null ? "" : detail.ToString()));
	}

	/// <summary>Runs the waiter the way WaJs.EnsureDetailedAsync does, with a fake clock (one look every 250 ms).</summary>
	private static (WaReadiness.Waiter.Verdict verdict, WaReadiness.Waiter waiter, double seconds) Run(FakePage page, int limitMs, bool waitForUser = false, Action<FakePage, int> during = null)
	{
		DateTime t = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
		var waiter = new WaReadiness.Waiter(t, TimeSpan.FromMilliseconds(limitMs), waitForUser);
		for (int i = 0; i < 100000; i++)
		{
			during?.Invoke(page, i);
			var v = waiter.Feed(WaProbe.Parse(page.Probe()), t);
			if (v == WaReadiness.Waiter.Verdict.Act)
			{
				page.Act(waiter.Action);
				t = t.AddMilliseconds(300);
				continue;
			}
			if (v != WaReadiness.Waiter.Verdict.Wait)
			{
				return (v, waiter, (t - new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc)).TotalSeconds);
			}
			t = t.AddMilliseconds(250);
		}
		throw new Exception("never ended");
	}

	private static WaProbe P(string dom, string wpp = "missing", bool? auth = null, int bridge = 0, bool loader = true)
	{
		string a = auth.HasValue ? (auth.Value ? "true" : "false") : "null";
		return WaProbe.Parse("{\"dom\":\"" + dom + "\",\"loader\":" + (loader ? "true" : "false") + ",\"wpp\":\"" + wpp + "\",\"auth\":" + a + ",\"bridge\":" + bridge + ",\"err\":null}");
	}

	private static int Main()
	{
		// Classify: every page state.
		Check("unreadable answer -> Unknown", WaReadiness.Classify(WaProbe.Parse("null")) == WaStage.Unknown);
		Check("garbage answer -> Unknown", WaReadiness.Classify(WaProbe.Parse("not json")) == WaStage.Unknown);
		Check("script error answer -> Unknown", WaReadiness.Classify(WaProbe.Parse("{\"err\":\"boom\"}")) == WaStage.Unknown);
		Check("starting -> Loading", WaReadiness.Classify(P("loading")) == WaStage.Loading);
		Check("QR page -> QrCode", WaReadiness.Classify(P("qr", "ready", false, WaReadiness.BridgeVersion)) == WaStage.QrCode);
		Check("open in another window -> OtherWindow", WaReadiness.Classify(P("elsewhere")) == WaStage.OtherWindow);
		Check("chats, wa-js missing -> SignedIn (campaign may start)", WaReadiness.Classify(P("chats")) == WaStage.SignedIn);
		Check("chats, wa-js loading -> SignedIn", WaReadiness.Classify(P("chats", "loading")) == WaStage.SignedIn);
		Check("chats, wa-js ready, no bridge -> SignedIn", WaReadiness.Classify(P("chats", "ready", true, 0)) == WaStage.SignedIn);
		Check("chats, wa-js ready, old bridge v1 -> SignedIn", WaReadiness.Classify(P("chats", "ready", true, 1)) == WaStage.SignedIn);
		Check("chats, wa-js says not signed in -> SignedIn but never Ready", WaReadiness.Classify(P("chats", "ready", false, WaReadiness.BridgeVersion)) == WaStage.SignedIn);
		Check("chats, wa-js ready, old bridge v2 (no ticks) -> SignedIn", WaReadiness.Classify(P("chats", "ready", true, 2)) == WaStage.SignedIn);
		Check("chats, wa-js ready, signed in, current bridge -> Ready", WaReadiness.Classify(P("chats", "ready", true, WaReadiness.BridgeVersion)) == WaStage.Ready);
		Check("probe JSON encoded twice (ExecuteScriptAsync) is read", WaReadiness.Classify(WaProbe.Parse(Newtonsoft.Json.JsonConvert.SerializeObject("{\"dom\":\"chats\",\"wpp\":\"ready\",\"auth\":true,\"bridge\":" + WaReadiness.BridgeVersion + "}"))) == WaStage.Ready);
		Check("IsSignedIn: SignedIn and Ready only", WaReadiness.IsSignedIn(WaStage.SignedIn) && WaReadiness.IsSignedIn(WaStage.Ready) && !WaReadiness.IsSignedIn(WaStage.QrCode) && !WaReadiness.IsSignedIn(WaStage.Loading) && !WaReadiness.IsSignedIn(WaStage.Unknown));
		Check("NeedsUser: QR and other window", WaReadiness.NeedsUser(WaStage.QrCode) && WaReadiness.NeedsUser(WaStage.OtherWindow) && !WaReadiness.NeedsUser(WaStage.Loading));

		// NextAction.
		Check("no loader yet -> nothing to load", WaReadiness.NextAction(P("loading", loader: false)) == WaAction.None);
		Check("loader, no wa-js -> load wa-js (also on the QR page)", WaReadiness.NextAction(P("qr")) == WaAction.InjectLibrary);
		Check("wa-js loading, no bridge -> load bridge", WaReadiness.NextAction(P("qr", "loading")) == WaAction.InjectBridge);
		Check("old bridge v1 -> load bridge v2", WaReadiness.NextAction(P("chats", "ready", true, 1)) == WaAction.InjectBridge);
		Check("old bridge v2 -> load the current bridge (delivered/read ticks)", WaReadiness.NextAction(P("chats", "ready", true, 2)) == WaAction.InjectBridge);
		Check("all loaded -> nothing", WaReadiness.NextAction(P("chats", "ready", true, WaReadiness.BridgeVersion)) == WaAction.None);
		Check("unreadable -> nothing", WaReadiness.NextAction(WaProbe.Parse(null)) == WaAction.None);

		// Waiter scenarios.
		var page = new FakePage { Dom = "chats", Loader = true };
		var r = Run(page, 20000);
		Check("signed in, nothing loaded -> Ready after loading wa-js and the bridge once", r.verdict == WaReadiness.Waiter.Verdict.Ready && page.LibraryLoads == 1 && page.BridgeLoads == 1, r.verdict + " lib=" + page.LibraryLoads + " bridge=" + page.BridgeLoads);

		page = new FakePage { Dom = "chats", Loader = true, Wpp = "ready", Auth = true, Bridge = WaReadiness.BridgeVersion };
		r = Run(page, 20000);
		Check("already ready -> Ready at the first look, nothing loaded", r.verdict == WaReadiness.Waiter.Verdict.Ready && r.waiter.Probes == 1 && page.LibraryLoads == 0);

		page = new FakePage { Dom = "qr", Loader = true };
		r = Run(page, 20000);
		Check("QR page, caller does not wait for the user -> NeedsUser at once", r.verdict == WaReadiness.Waiter.Verdict.NeedsUser && r.seconds < 1);

		page = new FakePage { Dom = "qr", Loader = true };
		r = Run(page, 600000, waitForUser: true, during: (pg, i) => { if (i == 40) pg.SignIn(); });
		Check("QR page, user scans -> Ready right after the scan (wa-js loaded on the QR page)", r.verdict == WaReadiness.Waiter.Verdict.Ready && page.LibraryLoads == 1, r.verdict + " lib=" + page.LibraryLoads + " t=" + r.seconds);

		page = new FakePage { Dom = "chats", Loader = true, Wpp = "ready", Auth = true, Bridge = WaReadiness.BridgeVersion };
		r = Run(page, 20000, during: (pg, i) => { if (i == 0) pg.Reload(); if (i == 4) { pg.Loader = true; } if (i == 8) pg.SignIn(); });
		Check("page reloads (wa-js gone) -> wa-js and bridge loaded again, then Ready", r.verdict == WaReadiness.Waiter.Verdict.Ready && page.LibraryLoads == 1 && page.BridgeLoads == 1, r.verdict + " lib=" + page.LibraryLoads);

		page = new FakePage { Dom = "chats", Loader = true, ProbeFails = true };
		r = Run(page, 20000, during: (pg, i) => { if (i == 10) pg.ProbeFails = false; });
		Check("ten failed looks (page navigating) do not stop the wait -> Ready", r.verdict == WaReadiness.Waiter.Verdict.Ready && r.waiter.FailedProbes == 10, r.verdict + " failed=" + r.waiter.FailedProbes);

		page = new FakePage { Dom = "chats", Loader = true, ProbeFails = true };
		r = Run(page, 20000);
		Check("page never answers -> TimedOut at the deadline (20 s), not before", r.verdict == WaReadiness.Waiter.Verdict.TimedOut && r.seconds >= 20 && r.seconds < 21, r.verdict + " t=" + r.seconds);

		page = new FakePage { Dom = "chats", Loader = true, DropsLibrary = true };
		r = Run(page, 20000);
		Check("page that drops wa-js -> GaveUp after 3 loads (old sending path)", r.verdict == WaReadiness.Waiter.Verdict.GaveUp && page.LibraryLoads == WaReadiness.Waiter.MaxLibraryInjections, r.verdict + " lib=" + page.LibraryLoads);

		page = new FakePage { Dom = "chats", Loader = false };
		r = Run(page, 20000);
		Check("signed in but no WhatsApp loader -> TimedOut, wa-js never forced in", r.verdict == WaReadiness.Waiter.Verdict.TimedOut && page.LibraryLoads == 0);

		page = new FakePage { Dom = "chats", Loader = true, WppReadyAfterLooks = 30 };
		r = Run(page, 20000);
		Check("slow wa-js start (about 8 s) -> Ready, loaded once", r.verdict == WaReadiness.Waiter.Verdict.Ready && page.LibraryLoads == 1, r.verdict + " t=" + r.seconds);

		page = new FakePage { Dom = "elsewhere", Loader = true };
		r = Run(page, 20000);
		Check("open in another window -> NeedsUser", r.verdict == WaReadiness.Waiter.Verdict.NeedsUser);

		page = new FakePage { Dom = "chats", Loader = true, Wpp = "ready", Auth = true, Bridge = WaReadiness.BridgeVersion };
		r = Run(page, 600000, waitForUser: true, during: (pg, i) => { if (i == 0) { pg.Reload(); pg.Dom = "qr"; pg.Loader = true; } if (i == 100) pg.SignIn(); });
		Check("signed out mid-campaign (QR), waiting for the user, scan -> Ready", r.verdict == WaReadiness.Waiter.Verdict.Ready, r.verdict + " t=" + r.seconds);

		int failed = 0;
		var sb = new StringBuilder();
		foreach (var x in results) if (!x.ok) failed++;
		sb.AppendLine("## WhatsApp readiness (wa-readiness) tests").AppendLine().AppendLine((results.Count - failed) + " of " + results.Count + " passed").AppendLine();
		foreach (var x in results) sb.AppendLine("- " + (x.ok ? "pass" : "FAIL") + ": " + x.name + (x.ok ? "" : " -> " + x.detail));
		Console.Write(sb.ToString());
		string report = Environment.GetEnvironmentVariable("WA_READINESS_TEST_REPORT");
		if (!string.IsNullOrEmpty(report)) File.WriteAllText(report, sb.ToString(), new UTF8Encoding(false));
		return failed == 0 ? 0 : 1;
	}
}
