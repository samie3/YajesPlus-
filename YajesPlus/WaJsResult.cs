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
		/// <summary>WhatsApp's server confirmed the message (ack 1 or more: one grey tick or better).</summary>
		Sent,
		/// <summary>Handed to WhatsApp Web, not confirmed by the server in time (ack 0, the clock icon). It may still go
		/// out, so it is never sent again, and it is not shown as "Sent".</summary>
		Pending,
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
		/// <summary>WhatsApp's ack for the message: -1 error, 0 clock (not on the server), 1 server, 2 delivered, 3 read.</summary>
		internal int? Ack;
		/// <summary>True when the message was found in the chat, false when it was not, null when not looked.</summary>
		internal bool? InChat;
		/// <summary>The bridge's answer as received, for the log.</summary>
		internal string Raw;
	}

	internal enum ConfirmState
	{
		/// <summary>The message is in the chat and the server confirmed it.</summary>
		Sent,
		/// <summary>The message is in the chat with the clock icon.</summary>
		Pending,
		/// <summary>The message is in the chat and failed (ack below 0).</summary>
		Failed,
		/// <summary>No such message in the chat.</summary>
		Missing,
		/// <summary>Could not look (helper not ready, error).</summary>
		Unknown
	}

	internal sealed class Confirm
	{
		internal ConfirmState State;
		internal int? Ack;
		internal string Why;
		internal string Raw;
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
		Send send = ParseSendCore(json);
		send.Raw = json ?? "";
		return send;
	}

	private static Send ParseSendCore(string json)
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
		int? ack = value.Value<int?>("ack");
		bool? inChat = value.Value<bool?>("inChat");
		string id = value.Value<string>("id");
		if (state == "sent")
		{
			// Sent only with the server's confirmation. An answer without an ack (an older bridge) is not trusted.
			if (ack.HasValue && ack.Value >= 1)
			{
				return new Send { State = SendState.Sent, MessageId = id, Ack = ack, InChat = inChat };
			}
			return new Send { State = SendState.Pending, MessageId = id, Ack = ack, InChat = inChat, Why = "no server ack" };
		}
		if (state == "pending")
		{
			return new Send { State = SendState.Pending, MessageId = id, Ack = ack, InChat = inChat, Why = "ack " + (ack ?? 0) };
		}
		if (state == "no")
		{
			return new Send { State = SendState.NotOnWhatsApp };
		}
		return new Send { State = stage == "check" ? SendState.FailedBeforeSend : SendState.FailedWhileSending, MessageId = id, Ack = ack, InChat = inChat, Why = value.Value<string>("why") ?? "error" };
	}

	internal static Confirm ParseConfirm(string json)
	{
		JObject answer = Read(json);
		Confirm confirm = new Confirm { State = ConfirmState.Unknown, Raw = json ?? "" };
		if (answer == null)
		{
			confirm.Why = "no answer";
			return confirm;
		}
		if (answer.Value<bool?>("ok") != true || !(answer["value"] is JObject value))
		{
			confirm.Why = answer.Value<string>("why") ?? "error";
			return confirm;
		}
		confirm.Ack = value.Value<int?>("ack");
		confirm.Why = value.Value<string>("why");
		switch (value.Value<string>("state"))
		{
		case "sent":
			confirm.State = confirm.Ack.HasValue && confirm.Ack.Value >= 1 ? ConfirmState.Sent : ConfirmState.Pending;
			break;
		case "pending":
			confirm.State = ConfirmState.Pending;
			break;
		case "error":
			confirm.State = ConfirmState.Failed;
			break;
		case "missing":
			confirm.State = ConfirmState.Missing;
			break;
		default:
			confirm.State = ConfirmState.Unknown;
			break;
		}
		return confirm;
	}
}
