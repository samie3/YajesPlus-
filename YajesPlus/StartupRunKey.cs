using System;
using Microsoft.Win32;

namespace YajesPlus;

/// <summary>
/// ScheduleChecker.exe (a prebuilt helper) adds itself to Windows startup by opening
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Run for writing. It only opens the key, so on a profile where the
/// key does not exist yet (new Windows accounts, some clean images) its startup entry was silently never written and
/// scheduled sends stopped after a restart. Yajes Plus creates the key before ScheduleChecker can run.
/// </summary>
internal static class StartupRunKey
{
	private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

	/// <summary>Creates the per-user Run key when it is missing. Never throws; returns whether the key exists.</summary>
	public static bool Ensure()
	{
		try
		{
			using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true))
			{
				return key != null;
			}
		}
		catch (Exception)
		{
			return false;
		}
	}
}
