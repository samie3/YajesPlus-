using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

/// <summary>
/// 1.0.23 (P0.4): Settings > Background, kept in SysFiles\background.json (per Windows user):
/// - Tray: closing the window keeps Yajes Plus running in the notification area, so schedules still start.
/// - StartWithWindows: a per-user Run entry starts Yajes Plus hidden in the tray at sign-in (only with Tray on, so a
///   hidden start always has an icon to come back from).
/// - Notify: a desktop notification when a schedule starts, is missed or cannot start. Optional and never required:
///   when Windows notifications are off or denied nothing is shown and the schedule runs exactly the same.
/// All off by default (a fresh install behaves as before). Pure logic, unit tested (tools/tests/scheduler).
/// </summary>
internal sealed class BackgroundOptions
{
	public const string FileName = "background.json";

	/// <summary>Name of the value under HKCU\Software\Microsoft\Windows\CurrentVersion\Run.</summary>
	public const string RunValueName = "YajesPlus";

	/// <summary>Command line switch of a start from the Run entry: open hidden in the tray.</summary>
	public const string BackgroundSwitch = "--background";

	public bool Tray;

	public bool StartWithWindows;

	public bool Notify;

	public static BackgroundOptions Load(string path)
	{
		BackgroundOptions options = new BackgroundOptions();
		try
		{
			if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
			{
				JObject json = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
				options.Tray = json.Value<bool?>("tray") ?? false;
				options.StartWithWindows = json.Value<bool?>("startWithWindows") ?? false;
				options.Notify = json.Value<bool?>("notify") ?? false;
			}
		}
		catch (Exception)
		{
		}
		options.Normalize();
		return options;
	}

	/// <summary>Start with Windows needs the tray (a hidden start must have a way back).</summary>
	public void Normalize()
	{
		if (!Tray)
		{
			StartWithWindows = false;
		}
	}

	public void Save(string path)
	{
		Normalize();
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder))
		{
			Directory.CreateDirectory(folder);
		}
		JObject json = new JObject { ["tray"] = Tray, ["startWithWindows"] = StartWithWindows, ["notify"] = Notify };
		string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		File.WriteAllText(temp, json.ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(path))
		{
			File.Replace(temp, path, null);
		}
		else
		{
			File.Move(temp, path);
		}
	}

	/// <summary>The Run entry's command line for this exe.</summary>
	public static string RunCommand(string exePath)
	{
		return "\"" + (exePath ?? "").Trim('"') + "\" " + BackgroundSwitch;
	}

	/// <summary>Whether a Run entry already points at this exe (any case, with or without quotes and the switch).</summary>
	public static bool RunCommandIsFor(string command, string exePath)
	{
		if (string.IsNullOrWhiteSpace(command) || string.IsNullOrWhiteSpace(exePath))
		{
			return false;
		}
		string value = command.Trim();
		string exe = exePath.Trim('"');
		if (value.StartsWith("\"", StringComparison.Ordinal))
		{
			int end = value.IndexOf('"', 1);
			value = end > 0 ? value.Substring(1, end - 1) : value.Trim('"');
		}
		else
		{
			int space = value.IndexOf(" --", StringComparison.Ordinal);
			value = space > 0 ? value.Substring(0, space) : value;
		}
		return string.Equals(Path.GetFullPath(value), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>Removes the background switch from the start arguments (the rest is passed on unchanged: a schedule id
	/// from an older ScheduleChecker start). True when it was there.</summary>
	public static bool TakeBackgroundSwitch(ref string[] args)
	{
		if (args == null || args.Length == 0)
		{
			return false;
		}
		bool found = false;
		System.Collections.Generic.List<string> rest = new System.Collections.Generic.List<string>();
		foreach (string arg in args)
		{
			if (string.Equals(arg, BackgroundSwitch, StringComparison.OrdinalIgnoreCase))
			{
				found = true;
			}
			else
			{
				rest.Add(arg);
			}
		}
		args = rest.ToArray();
		return found;
	}
}
