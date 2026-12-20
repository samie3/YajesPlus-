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

		WaJsResult.Send s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"wid\":\"966559577588@c.us\",\"id\":\"true_966559577588@c.us_ABC\",\"ack\":1,\"inChat\":true}}");
		Expect("sent with server ack 1 -> Sent with id, ack and in chat", s.State == WaJsResult.SendState.Sent && s.MessageId == "true_966559577588@c.us_ABC" && s.Ack == 1 && s.InChat == true);
		Expect("raw answer kept for the log", s.Raw.Contains("\"ack\":1"));
		// 1.0.15 answered "sent" for any send that did not throw; such an answer (no ack) is not trusted any more.
		s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"id\":\"true_x_ABC\"}}");
		Expect("sent without an ack (old bridge) -> Pending, not Sent", s.State == WaJsResult.SendState.Pending);
		s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"id\":\"true_x_ABC\",\"ack\":0}}");
		Expect("sent with ack 0 -> Pending", s.State == WaJsResult.SendState.Pending);
		s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"pending\",\"stage\":\"send\",\"id\":\"true_x_ABC\",\"ack\":0,\"inChat\":true}}");
		Expect("pending (clock icon) -> Pending with ack 0 and in chat", s.State == WaJsResult.SendState.Pending && s.Ack == 0 && s.InChat == true);
		s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"send\",\"id\":\"true_x_ABC\",\"ack\":-1,\"why\":\"ack -1\"}}");
		Expect("ack -1 -> FailedWhileSending", s.State == WaJsResult.SendState.FailedWhileSending && s.Ack == -1);
		s = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"send\",\"why\":\"ERROR_NETWORK\"}}");
		Expect("WhatsApp send result ERROR_NETWORK -> FailedWhileSending", s.State == WaJsResult.SendState.FailedWhileSending && s.Why == "ERROR_NETWORK");
		Expect("no -> NotOnWhatsApp", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"no\",\"stage\":\"check\"}}").State == WaJsResult.SendState.NotOnWhatsApp);
		Expect("error at check -> FailedBeforeSend (old path may try)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"check\",\"why\":\"logged_out\"}}").State == WaJsResult.SendState.FailedBeforeSend);
		Expect("error at send -> FailedWhileSending (never retried)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"send\",\"why\":\"timeout\"}}").State == WaJsResult.SendState.FailedWhileSending);
		Expect("no answer in time -> FailedWhileSending (may be on its way)", WaJsResult.ParseSend(null).State == WaJsResult.SendState.FailedWhileSending);
		Expect("call never started -> FailedBeforeSend", WaJsResult.ParseSend(WaJsResult.NotStarted).State == WaJsResult.SendState.FailedBeforeSend);
		Expect("page reloaded mid-send -> FailedWhileSending", WaJsResult.ParseSend("{\"ok\":false,\"why\":\"page reloaded\"}").State == WaJsResult.SendState.FailedWhileSending);

		WaJsResult.Confirm f = WaJsResult.ParseConfirm("{\"ok\":true,\"value\":{\"state\":\"sent\",\"ack\":2}}");
		Expect("confirm: in chat with ack 2 -> Sent", f.State == WaJsResult.ConfirmState.Sent && f.Ack == 2);
		Expect("confirm: in chat with the clock -> Pending", WaJsResult.ParseConfirm("{\"ok\":true,\"value\":{\"state\":\"pending\",\"ack\":0}}").State == WaJsResult.ConfirmState.Pending);
		Expect("confirm: not in chat -> Missing", WaJsResult.ParseConfirm("{\"ok\":true,\"value\":{\"state\":\"missing\"}}").State == WaJsResult.ConfirmState.Missing);
		Expect("confirm: failed -> Failed", WaJsResult.ParseConfirm("{\"ok\":true,\"value\":{\"state\":\"error\",\"ack\":-1}}").State == WaJsResult.ConfirmState.Failed);
		Expect("confirm: helper not ready -> Unknown", WaJsResult.ParseConfirm("{\"ok\":true,\"value\":{\"state\":\"unknown\",\"why\":\"loading\"}}").State == WaJsResult.ConfirmState.Unknown);
		Expect("confirm: no answer -> Unknown", WaJsResult.ParseConfirm(null).State == WaJsResult.ConfirmState.Unknown);
		Console.WriteLine(failed == 0 ? "all passed" : failed + " failed");
		return failed == 0 ? 0 : 1;
	}
}
