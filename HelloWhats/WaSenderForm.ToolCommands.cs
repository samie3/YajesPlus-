using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace HelloWhats;

public partial class WaSenderForm
{
	private static Dictionary<string, Func<WaSenderForm, string, JObject, WebCommandResult>> toolCommandHandlers;

	private static bool RegisterToolCommands(string prefix, Func<WaSenderForm, string, JObject, WebCommandResult> handler)
	{
		if (string.IsNullOrWhiteSpace(prefix) || handler == null)
		{
			return false;
		}
		if (toolCommandHandlers == null)
		{
			toolCommandHandlers = new Dictionary<string, Func<WaSenderForm, string, JObject, WebCommandResult>>(StringComparer.OrdinalIgnoreCase);
		}
		toolCommandHandlers[prefix] = handler;
		return true;
	}

	private bool IsToolCommand(string type)
	{
		if (toolCommandHandlers == null || string.IsNullOrEmpty(type))
		{
			return false;
		}
		foreach (KeyValuePair<string, Func<WaSenderForm, string, JObject, WebCommandResult>> entry in toolCommandHandlers)
		{
			if (type.StartsWith(entry.Key, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private WebCommandResult ExecuteToolCommand(string type, JObject payload)
	{
		if (toolCommandHandlers != null)
		{
			foreach (KeyValuePair<string, Func<WaSenderForm, string, JObject, WebCommandResult>> entry in toolCommandHandlers)
			{
				if (type.StartsWith(entry.Key, StringComparison.OrdinalIgnoreCase))
				{
					return entry.Value(this, type, payload);
				}
			}
		}
		throw new InvalidOperationException("Unknown command: " + type);
	}
}
