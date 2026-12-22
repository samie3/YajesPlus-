using System;
using System.Collections.Generic;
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
		/// <summary>WhatsApp's ack when the send returned (1 = sent, 2 = delivered, 3 = read); null when not given.</summary>
		internal int? Ack;
		/// <summary>The message's own id (the part after the chat in MessageId), used to match later delivered/read ticks.</summary>
		internal string Key;
		/// <summary>True when "typing…" was shown before the send.</summary>
		internal bool Typed;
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
			// 1.0.19: ack, key and typed are extra information only; "sent" stays decided by the state alone.
			int? ack = null;
			try
			{
				ack = value["ack"] != null && value["ack"].Type == JTokenType.Integer ? value.Value<int>("ack") : (int?)null;
			}
			catch (Exception)
			{
				ack = null;
			}
			string id = value.Value<string>("id");
			string key = value["key"] != null && value["key"].Type == JTokenType.String ? value.Value<string>("key") : KeyOf(id);
			return new Send { State = SendState.Sent, MessageId = id, Ack = ack, Key = key ?? "", Typed = value["typed"] != null && value["typed"].Type == JTokenType.Boolean && value.Value<bool>("typed") };
		}
		if (state == "no")
		{
			// Bridge 4: for a group, why says which (not_found, not_member, admins_only, community).
			return new Send { State = SendState.NotOnWhatsApp, Why = value["why"] != null && value["why"].Type == JTokenType.String ? value.Value<string>("why") : null };
		}
		return new Send { State = stage == "check" ? SendState.FailedBeforeSend : SendState.FailedWhileSending, Why = value.Value<string>("why") ?? "error" };
	}

	/// <summary>The status a group gets when the bridge said "no" for it (SendStatusEnum name): GroupNotFound when the
	/// account has no such group, CantSend_Group_Admin_Only_Or_Removed when it cannot post there (only admins send, it
	/// left or was removed, or it is a community's parent group).</summary>
	internal static string GroupStatus(string why)
	{
		return why == "not_found" ? "GroupNotFound" : "CantSend_Group_Admin_Only_Or_Removed";
	}

	/// <summary>"true_966500000000@c.us_3EB0AA" -> "3EB0AA" (the same message id whatever the chat is called).</summary>
	internal static string KeyOf(string messageId)
	{
		if (string.IsNullOrEmpty(messageId))
		{
			return "";
		}
		string[] parts = messageId.Split('_');
		return parts.Length >= 3 ? parts[2] : messageId;
	}

	/// <summary>The app's answer from wa-bridge.js takeAcks(): [[key, ack], ...]. Bad entries are skipped; never throws.</summary>
	internal static List<KeyValuePair<string, int>> ParseAcks(string json)
	{
		List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return list;
		}
		try
		{
			JToken token = JToken.Parse(json);
			if (token.Type == JTokenType.String)
			{
				token = JToken.Parse(token.Value<string>());
			}
			if (!(token is JArray array))
			{
				return list;
			}
			foreach (JToken item in array)
			{
				if (item is JArray pair && pair.Count >= 2 && pair[0].Type == JTokenType.String && pair[1].Type == JTokenType.Integer)
				{
					string key = pair[0].Value<string>();
					int ack = pair[1].Value<int>();
					if (!string.IsNullOrEmpty(key) && key.Length <= 128 && ack >= 2 && ack <= 4)
					{
						list.Add(new KeyValuePair<string, int>(key, ack));
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return list;
	}
}
