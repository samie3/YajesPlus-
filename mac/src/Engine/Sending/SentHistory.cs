using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace YajesPlus.Mac.Sending;

/// <summary>When each number last got a message from this Mac (sent-history.json), for "Skip numbers already sent"
/// (the Windows Safety Center cooldown, 14 days by default). Keys are digits only (RunOnce.Key).</summary>
internal sealed class SentHistory
{
	private readonly object sync = new object();

	private Dictionary<string, DateTime> sent;

	public static SentHistory Shared { get; private set; } = new SentHistory();

	/// <summary>For tests: read the file of the current data folder again.</summary>
	public static void Reset()
	{
		Shared = new SentHistory();
	}

	private Dictionary<string, DateTime> Map()
	{
		if (sent != null)
		{
			return sent;
		}
		try
		{
			if (File.Exists(MacPaths.SentHistoryFile))
			{
				sent = JsonConvert.DeserializeObject<Dictionary<string, DateTime>>(File.ReadAllText(MacPaths.SentHistoryFile));
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("history.load", ex);
		}
		return sent ??= new Dictionary<string, DateTime>(StringComparer.Ordinal);
	}

	public bool SentWithin(string number, int days, DateTime now)
	{
		if (days <= 0)
		{
			return false;
		}
		string key = RunOnce.Key(number);
		lock (sync)
		{
			return key.Length > 0 && Map().TryGetValue(key, out DateTime at) && now.ToUniversalTime() - at < TimeSpan.FromDays(days);
		}
	}

	public void Record(string number, DateTime now)
	{
		string key = RunOnce.Key(number);
		if (key.Length == 0)
		{
			return;
		}
		lock (sync)
		{
			Dictionary<string, DateTime> map = Map();
			map[key] = now.ToUniversalTime();
			if (map.Count > 200000)
			{
				List<string> old = new List<string>();
				foreach (KeyValuePair<string, DateTime> item in map)
				{
					if (now.ToUniversalTime() - item.Value > TimeSpan.FromDays(366))
					{
						old.Add(item.Key);
					}
				}
				old.ForEach(k => map.Remove(k));
			}
			try
			{
				MacPaths.WriteAtomic(MacPaths.SentHistoryFile, JsonConvert.SerializeObject(map));
			}
			catch (Exception ex)
			{
				MacLog.Error("history.save", ex);
			}
		}
	}
}
