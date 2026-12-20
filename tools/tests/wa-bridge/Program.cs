using System;
using YajesPlus;

// The answers below are exactly what assets/wa/wa-bridge.js returns through run/take (see wa-bridge.test.js).
internal static class Program
{
	private static int failed;

	private static void Expect(string name, bool ok)
	{
		Console.WriteLine((ok ? "pass: " : "FAIL: ") + name);
		if (!ok)
		{
			failed++;
		}
	}

	private static int Main()
	{
		WaJsResult.Check c = WaJsResult.ParseCheck("{\"ok\":true,\"value\":{\"state\":\"yes\",\"wid\":\"966559577588@c.us\",\"biz\":true}}");
		Expect("yes -> OnWhatsApp, wid, business", c.State == WaJsResult.NumberState.OnWhatsApp && c.Wid == "966559577588@c.us" && c.IsBusiness);
		Expect("no -> NotOnWhatsApp", WaJsResult.ParseCheck("{\"ok\":true,\"value\":{\"state\":\"no\"}}").State == WaJsResult.NumberState.NotOnWhatsApp);
		Expect("unknown (signed out) -> Unknown", WaJsResult.ParseCheck("{\"ok\":true,\"value\":{\"state\":\"unknown\",\"why\":\"logged_out\"}}").State == WaJsResult.NumberState.Unknown);
		Expect("bridge error -> Unknown", WaJsResult.ParseCheck("{\"ok\":false,\"why\":\"boom\"}").State == WaJsResult.NumberState.Unknown);
		Expect("no answer (timeout) -> Unknown", WaJsResult.ParseCheck(null).State == WaJsResult.NumberState.Unknown);
		Expect("not started -> Unknown", WaJsResult.ParseCheck(WaJsResult.NotStarted).State == WaJsResult.NumberState.Unknown);
		Expect("garbage -> Unknown", WaJsResult.ParseCheck("<html>").State == WaJsResult.NumberState.Unknown);

		WaJsResult.Send s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"wid\":\"966559577588@c.us\",\"id\":\"true_966559577588@c.us_ABC\"}}");
		Expect("sent -> Sent with id", s.State == WaJsResult.SendState.Sent && s.MessageId == "true_966559577588@c.us_ABC");
		Expect("no -> NotOnWhatsApp", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"no\",\"stage\":\"check\"}}").State == WaJsResult.SendState.NotOnWhatsApp);
		Expect("error at check -> FailedBeforeSend (old path may try)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"check\",\"why\":\"logged_out\"}}").State == WaJsResult.SendState.FailedBeforeSend);
		Expect("error at send -> FailedWhileSending (never retried)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"send\",\"why\":\"timeout\"}}").State == WaJsResult.SendState.FailedWhileSending);
		Expect("no answer in time -> FailedWhileSending (may be on its way)", WaJsResult.ParseSend(null).State == WaJsResult.SendState.FailedWhileSending);
		Expect("call never started -> FailedBeforeSend", WaJsResult.ParseSend(WaJsResult.NotStarted).State == WaJsResult.SendState.FailedBeforeSend);
		Expect("page reloaded mid-send -> FailedWhileSending", WaJsResult.ParseSend("{\"ok\":false,\"why\":\"page reloaded\"}").State == WaJsResult.SendState.FailedWhileSending);
		Console.WriteLine(failed == 0 ? "all passed" : failed + " failed");
		return failed == 0 ? 0 : 1;
	}
}
