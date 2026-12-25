using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

/// <summary>
/// The block list in Settings > Sending (Web UI). Same file the sending loop reads (Config.getBlocklistFile, one number
/// per line); it replaces the block list button of the old Settings window, which is no longer opened anywhere.
/// </summary>
public partial class YajesForm
{
	private WebCommandResult ExecuteBlockListCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "blocklist.get":
			return new WebCommandResult { Data = new { numbers = ReadBlockList() } };
		case "blocklist.save":
			List<string> numbers = NormalizeBlockList((payload?["numbers"] as JArray)?.Select(token => Convert.ToString(token)) ?? Enumerable.Empty<string>());
			string path = Config.getBlocklistFile();
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			Utils.WriteAllTextAtomic(path, string.Join("\r\n", numbers));
			ComplianceChanged();
			return new WebCommandResult { Data = new { numbers } };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static List<string> ReadBlockList()
	{
		try
		{
			string path = Config.getBlocklistFile();
			return File.Exists(path) ? NormalizeBlockList(File.ReadAllLines(path)) : new List<string>();
		}
		catch (Exception ex)
		{
			Utils.LogError("BlockList.Read", ex);
			return new List<string>();
		}
	}

	/// <summary>Digits only (the sending loop compares numbers without "+", spaces or dashes), no duplicates, in order.</summary>
	internal static List<string> NormalizeBlockList(IEnumerable<string> lines)
	{
		List<string> result = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (string line in lines ?? Enumerable.Empty<string>())
		{
			string digits = new string((line ?? "").Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : ' ').Where(char.IsDigit).ToArray());
			if (digits.Length >= 5 && seen.Add(digits))
			{
				result.Add(digits);
			}
		}
		return result;
	}
}
