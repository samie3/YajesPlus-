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
		WaJsResult.Send groupNo = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"no\",\"stage\":\"check\",\"why\":\"admins_only\"}}");
		Expect("group no (admins only) -> NotOnWhatsApp with why", groupNo.State == WaJsResult.SendState.NotOnWhatsApp && groupNo.Why == "admins_only");
		Expect("group admins only / removed / community -> CantSend_Group_Admin_Only_Or_Removed", WaJsResult.GroupStatus("admins_only") == "CantSend_Group_Admin_Only_Or_Removed" && WaJsResult.GroupStatus("not_member") == "CantSend_Group_Admin_Only_Or_Removed" && WaJsResult.GroupStatus("community") == "CantSend_Group_Admin_Only_Or_Removed");
		Expect("group not found -> GroupNotFound", WaJsResult.GroupStatus("not_found") == "GroupNotFound");
		Expect("number no (no why) -> NotOnWhatsApp, why empty", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"no\",\"stage\":\"check\"}}").Why == null);
		WaJsResult.Send groupSent = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"id\":\"true_120363000000000001@g.us_3EB0GG_966500000000@c.us\",\"ack\":1}}");
		Expect("group sent: key from the group message id", groupSent.State == WaJsResult.SendState.Sent && groupSent.Key == "3EB0GG");
		Expect("error at check -> FailedBeforeSend (old path may try)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"check\",\"why\":\"logged_out\"}}").State == WaJsResult.SendState.FailedBeforeSend);
		Expect("error at send -> FailedWhileSending (never retried)", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"error\",\"stage\":\"send\",\"why\":\"timeout\"}}").State == WaJsResult.SendState.FailedWhileSending);
		Expect("no answer in time -> FailedWhileSending (may be on its way)", WaJsResult.ParseSend(null).State == WaJsResult.SendState.FailedWhileSending);
		Expect("call never started -> FailedBeforeSend", WaJsResult.ParseSend(WaJsResult.NotStarted).State == WaJsResult.SendState.FailedBeforeSend);
		Expect("page reloaded mid-send -> FailedWhileSending", WaJsResult.ParseSend("{\"ok\":false,\"why\":\"page reloaded\"}").State == WaJsResult.SendState.FailedWhileSending);
		// 1.0.19: ack, key and typed come back with a sent message; "sent" itself is unchanged.
		WaJsResult.Send v3 = WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"id\":\"true_966559577588@c.us_ABC\",\"key\":\"ABC\",\"ack\":1,\"typed\":true}}");
		Expect("v3 sent -> Sent, key, ack 1, typed", v3.State == WaJsResult.SendState.Sent && v3.Key == "ABC" && v3.Ack == 1 && v3.Typed);
		Expect("v2 sent (no key) -> key from the id, ack unknown", s.Key == "ABC" && s.Ack == null && !s.Typed);
		Expect("ack null -> unknown", WaJsResult.ParseSend("{\"ok\":true,\"value\":{\"state\":\"sent\",\"stage\":\"send\",\"id\":\"x\",\"ack\":null}}").Ack == null);
		Expect("KeyOf", WaJsResult.KeyOf("true_123@lid_3EB0") == "3EB0" && WaJsResult.KeyOf("") == "" && WaJsResult.KeyOf("plain") == "plain");
		var acks = WaJsResult.ParseAcks("[[\"ABC\",3],[\"D\",2],[\"bad\",1],[5,3],[\"E\"],\"x\",[\"F\",4]]");
		Expect("takeAcks answer: good pairs only", acks.Count == 3 && acks[0].Key == "ABC" && acks[0].Value == 3 && acks[2].Key == "F");
		Expect("takeAcks answer encoded twice (ExecuteScriptAsync)", WaJsResult.ParseAcks(Newtonsoft.Json.JsonConvert.SerializeObject("[[\"A\",2]]")).Count == 1);
		Expect("takeAcks garbage / null -> empty", WaJsResult.ParseAcks("<html>").Count == 0 && WaJsResult.ParseAcks(null).Count == 0 && WaJsResult.ParseAcks("null").Count == 0);
		Console.WriteLine(failed == 0 ? "all passed" : failed + " failed");
		return failed == 0 ? 0 : 1;
	}
}
