using System;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

/// <summary>Where a WhatsApp Web page is, from one look at it (assets/wa/wa-probe.js).</summary>
internal enum WaStage
{
	/// <summary>The look failed (no page yet, page navigating, script error).</summary>
	Unknown,
	/// <summary>WhatsApp Web is starting or loading the chats.</summary>
	Loading,
	/// <summary>Signed out: the QR code is on the page.</summary>
	QrCode,
	/// <summary>"WhatsApp is open in another window" (Use here).</summary>
	OtherWindow,
	/// <summary>Signed in and the chats are on the page, but the sending helper (wa-js + bridge) is not ready.</summary>
	SignedIn,
	/// <summary>Signed in, chats on the page, wa-js ready and the bridge loaded: messages can be sent and confirmed.</summary>
	Ready
}

/// <summary>What the app should do to the page next so that it becomes <see cref="WaStage.Ready"/>.</summary>
internal enum WaAction
{
	None,
	/// <summary>Load wa-js (wa\wppconnect-wa.js): it is not in the page (first load, or the page reloaded).</summary>
	InjectLibrary,
	/// <summary>Load the bridge (wa\wa-bridge.js): wa-js is there, the bridge is missing or older.</summary>
	InjectBridge
}

/// <summary>One parsed answer of wa-probe.js.</summary>
internal sealed class WaProbe
{
	public bool Valid;
	public string Dom = "";
	public bool Loader;
	public string WaVersion;
	public string Wpp = "missing";
	public bool? Auth;
	public bool? Main;
	public int Bridge;
	public string Error;

	/// <summary>Parses the JSON string returned by ExecuteScriptAsync (itself JSON-encoded, or already decoded).
	/// Never throws: an unreadable answer is an invalid probe (stage Unknown).</summary>
	public static WaProbe Parse(string raw)
	{
		WaProbe probe = new WaProbe();
		if (string.IsNullOrWhiteSpace(raw) || raw == "null")
		{
			return probe;
		}
		try
		{
			string text = raw.Trim();
			if (text.StartsWith("\"", StringComparison.Ordinal))
			{
				text = JToken.Parse(text).Value<string>() ?? "";
			}
			JObject o = JObject.Parse(text);
			probe.Dom = o.Value<string>("dom") ?? "";
			probe.Loader = o.Value<bool?>("loader") ?? false;
			probe.WaVersion = o.Value<string>("wa");
			probe.Wpp = o.Value<string>("wpp") ?? "missing";
			probe.Auth = o.Value<bool?>("auth");
			probe.Main = o.Value<bool?>("main");
			probe.Bridge = o.Value<int?>("bridge") ?? 0;
			probe.Error = o.Value<string>("err");
			probe.Valid = probe.Error == null;
		}
		catch (Exception)
		{
			probe.Valid = false;
		}
		return probe;
	}

	public override string ToString()
	{
		return "dom=" + Dom + " wpp=" + Wpp + " auth=" + (Auth.HasValue ? Auth.Value.ToString().ToLowerInvariant() : "?") + " bridge=" + Bridge + " loader=" + (Loader ? "yes" : "no") + (WaVersion != null ? " wa=" + WaVersion : "") + (Error != null ? " err=" + Error : "");
	}
}

/// <summary>
/// The readiness rules for the WhatsApp Web page, kept apart from WebView2 so they can be unit tested
/// (tools/tests/wa-readiness). Used by WaJs (prepare the page), the campaign start (RunSingle, wait until signed in) and
/// the sending loop (pause while signed out, continue when signed in again).
/// </summary>
internal static class WaReadiness
{
	/// <summary>The bridge version this app ships (assets/wa/wa-bridge.js VERSION). 3 since 1.0.19 (delivered / read
	/// ticks, optional typing); 4 since 1.0.21 (group check before a send to a group).</summary>
	public const int BridgeVersion = 4;

	public static WaStage Classify(WaProbe probe)
	{
		if (probe == null || !probe.Valid)
		{
			return WaStage.Unknown;
		}
		switch (probe.Dom)
		{
		case "qr":
			return WaStage.QrCode;
		case "elsewhere":
			return WaStage.OtherWindow;
		case "chats":
			// The chat list on the page is the sign-in signal (as before 1.0.17); wa-js must also say "signed in" before
			// a message is sent through it.
			return probe.Wpp == "ready" && probe.Auth == true && probe.Bridge >= BridgeVersion ? WaStage.Ready : WaStage.SignedIn;
		default:
			return WaStage.Loading;
		}
	}

	/// <summary>Signed in with the chats on the page (wa-js may still be loading): a campaign can start.</summary>
	public static bool IsSignedIn(WaStage stage)
	{
		return stage == WaStage.SignedIn || stage == WaStage.Ready;
	}

	/// <summary>The user has to do something on the WhatsApp page (scan the QR code, or press "Use here").</summary>
	public static bool NeedsUser(WaStage stage)
	{
		return stage == WaStage.QrCode || stage == WaStage.OtherWindow;
	}

	/// <summary>What to load into the page now. wa-js is loaded as soon as WhatsApp's module loader is there (also on the
	/// QR page, the way WPPConnect does it), so it is ready the moment the user has scanned the code.</summary>
	public static WaAction NextAction(WaProbe probe)
	{
		if (probe == null || !probe.Valid)
		{
			return WaAction.None;
		}
		if (probe.Wpp == "missing")
		{
			return probe.Loader ? WaAction.InjectLibrary : WaAction.None;
		}
		return probe.Bridge < BridgeVersion ? WaAction.InjectBridge : WaAction.None;
	}

	/// <summary>
	/// Waits for a page to become ready, one probe at a time, with a deadline. Transient failures (a probe that could
	/// not run while the page reloads) never end the wait by themselves; only the deadline, or a page that clearly
	/// needs the user (QR code) when the caller does not want to wait for that, does.
	/// </summary>
	internal sealed class Waiter
	{
		private readonly DateTime started;

		private readonly TimeSpan limit;

		private readonly bool waitForUser;

		private int libraryInjections;

		public WaStage Last { get; private set; } = WaStage.Unknown;

		public WaProbe LastProbe { get; private set; }

		public int Probes { get; private set; }

		public int FailedProbes { get; private set; }

		/// <summary>The most times wa-js is loaded into one page during one wait (a page that drops it again and again is
		/// not going to keep it).</summary>
		public const int MaxLibraryInjections = 3;

		public Waiter(DateTime now, TimeSpan limit, bool waitForUser)
		{
			started = now;
			this.limit = limit;
			this.waitForUser = waitForUser;
		}

		public enum Verdict
		{
			/// <summary>Probe again after a short pause.</summary>
			Wait,
			/// <summary>Do <see cref="Action"/>, then probe again.</summary>
			Act,
			Ready,
			/// <summary>Signed out (or open elsewhere) and the caller does not wait for the user.</summary>
			NeedsUser,
			/// <summary>The deadline passed.</summary>
			TimedOut,
			/// <summary>wa-js would not stay in the page.</summary>
			GaveUp
		}

		public WaAction Action { get; private set; }

		public Verdict Feed(WaProbe probe, DateTime now)
		{
			Probes++;
			LastProbe = probe;
			Action = WaAction.None;
			WaStage stage = Classify(probe);
			Last = stage;
			if (stage == WaStage.Unknown)
			{
				FailedProbes++;
			}
			if (stage == WaStage.Ready)
			{
				return Verdict.Ready;
			}
			if (NeedsUser(stage) && !waitForUser)
			{
				// Still load wa-js on the QR page so it is ready right after the scan, but do not wait here.
				return Verdict.NeedsUser;
			}
			WaAction action = NextAction(probe);
			if (action == WaAction.InjectLibrary)
			{
				if (libraryInjections >= MaxLibraryInjections)
				{
					return now - started >= limit ? Verdict.TimedOut : Verdict.GaveUp;
				}
				libraryInjections++;
			}
			if (now - started >= limit)
			{
				return Verdict.TimedOut;
			}
			if (action != WaAction.None)
			{
				Action = action;
				return Verdict.Act;
			}
			return Verdict.Wait;
		}
	}
}
