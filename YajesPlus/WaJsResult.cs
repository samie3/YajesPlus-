using System;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

/// <summary>Reads the answers of wa\wa-bridge.js (see <see cref="WaJs"/>). No WebView2 here, so it is unit tested in
/// tools/tests/wa-bridge.</summary>
internal static class WaJsResult
{
	/// <summary>Answer used when a call never reached the page (bridge gone, page reloaded before the call).</summary>
	internal const string NotStarted = "{\"ok\":false,\"why\":\"not started\",\"notStarted\":true}";

	internal enum NumberState
	{
		/// <summary>WhatsApp said the number has an account.</summary>
		OnWhatsApp,
		/// <summary>WhatsApp said the number has no account. The only answer shown as "Not on WhatsApp".</summary>
		NotOnWhatsApp,
		/// <summary>Could not ask (not loaded, signed out, timeout, error). Never shown as "Not on WhatsApp".</summary>
		Unknown
	}

	internal enum SendState
	{
		Sent,
		NotOnWhatsApp,
		/// <summary>Nothing reached WhatsApp: the old sending path may try instead.</summary>
		FailedBeforeSend,
		/// <summary>The send started and did not confirm: the message may have gone out, so it is never sent again.</summary>
		FailedWhileSending
	}

	internal sealed class Check
	{
		internal NumberState State;
		internal string Wid;
		internal bool IsBusiness;
		internal string Why;
	}

	internal sealed class Send
	{
		internal SendState State;
		internal string MessageId;
		internal string Why;
	}

	private static JObject Read(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		try
		{
			return JObject.Parse(json);
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static Check ParseCheck(string json)
	{
		JObject answer = Read(json);
		if (answer == null)
		{
			return new Check { State = NumberState.Unknown, Why = "no answer" };
		}
		if (answer.Value<bool?>("ok") != true || !(answer["value"] is JObject value))
		{
			return new Check { State = NumberState.Unknown, Why = answer.Value<string>("why") ?? "error" };
		}
		switch (value.Value<string>("state"))
		{
		case "yes":
			return new Check { State = NumberState.OnWhatsApp, Wid = value.Value<string>("wid"), IsBusiness = value.Value<bool?>("biz") == true };
		case "no":
			return new Check { State = NumberState.NotOnWhatsApp };
		default:
			return new Check { State = NumberState.Unknown, Why = value.Value<string>("why") ?? "unknown" };
		}
	}

	internal static Send ParseSend(string json)
	{
		JObject answer = Read(json);
		if (answer == null)
		{
			// No answer in time: the send may be on its way.
			return new Send { State = SendState.FailedWhileSending, Why = "no answer" };
		}
		if (answer.Value<bool?>("ok") != true || !(answer["value"] is JObject value))
		{
			return new Send { State = answer.Value<bool?>("notStarted") == true ? SendState.FailedBeforeSend : SendState.FailedWhileSending, Why = answer.Value<string>("why") ?? "error" };
		}
		string state = value.Value<string>("state");
		string stage = value.Value<string>("stage");
		if (state == "sent")
		{
			return new Send { State = SendState.Sent, MessageId = value.Value<string>("id") };
		}
		if (state == "no")
		{
			return new Send { State = SendState.NotOnWhatsApp };
		}
		return new Send { State = stage == "check" ? SendState.FailedBeforeSend : SendState.FailedWhileSending, Why = value.Value<string>("why") ?? "error" };
	}
}
