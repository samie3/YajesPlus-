using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace YajesPlus;

/// <summary>
/// The 3-day free trial of this device (rules: <see cref="TrialLogic"/>). Read once per run (on the splash screen's
/// background task, before the splash decides what opens), then answered from memory with the current time, so a trial
/// that ends while the app is open ends on time. No network: the device id is the local machine id the licence check
/// already uses (<see cref="LicenseControl.GetHWID"/>, two local WMI queries).
///
/// The record is kept in two places, and the earliest valid start of the two wins, so deleting one never restarts the
/// trial (the missing copy is written again):
///  - <c>%LocalAppData%\WASenderOriginalLic\trial.dat</c>, next to the saved licence (uninstalling the MSI keeps it);
///  - <c>HKCU\Software\Yajes\Device</c> value <c>t</c> (a key the MSI never writes or removes).
/// Reinstalling the full app therefore never gives a new trial. The Store edition runs packaged: Windows keeps both
/// places inside the package's private data, so they last through Store updates and are removed with the app.
/// </summary>
public static class TrialClock
{
	private const string FileName = "trial.dat";

	private const string RegistryPath = @"Software\Yajes\Device";

	private const string RegistryValue = "t";

	private static readonly object Gate = new object();

	private static bool loaded;

	private static TrialLogic.State loadedState;

	private static DateTime startUtc;

	private static DateTime lastSeenUtc;

	private static string FilePath => Path.Combine(LicenseConstants.licenseFolderPath, FileName);

	/// <summary>Reads (and on the first start on this device, starts) the trial. Safe to call more than once.</summary>
	public static void Load()
	{
		lock (Gate)
		{
			if (loaded)
			{
				return;
			}
			DateTime now = DateTime.UtcNow;
			string device = DeviceId();
			TrialLogic.Status status;
			try
			{
				status = TrialLogic.Evaluate(new[] { ReadFile(), ReadRegistry() }, device, now);
			}
			catch (Exception ex)
			{
				Utils.LogError("Trial.Load", ex);
				status = new TrialLogic.Status { State = TrialLogic.State.Tampered, StartUtc = now, EndUtc = now };
			}
			loadedState = status.State;
			startUtc = status.StartUtc;
			lastSeenUtc = now;
			loaded = true;
			if (status.State == TrialLogic.State.Fresh || status.State == TrialLogic.State.Active || status.State == TrialLogic.State.Ended)
			{
				// Fresh: write the start. Active / ended: move last-seen forward and put back a copy that went missing.
				// A tampered record or a clock set back is left as it is (it already means "no trial").
				Save(startUtc, status.State == TrialLogic.State.Ended ? Max(now, startUtc + TrialLogic.Length) : now, device);
			}
			try
			{
				StartupStatus.Mark("trial: " + status.State.ToString().ToLowerInvariant() + (status.Active ? ", days left " + status.DaysLeft : ""));
			}
			catch (Exception)
			{
			}
		}
	}

	/// <summary>The trial right now.</summary>
	public static TrialLogic.Status Current
	{
		get
		{
			Load();
			lock (Gate)
			{
				DateTime now = DateTime.UtcNow;
				if (loadedState == TrialLogic.State.Tampered || loadedState == TrialLogic.State.ClockBack)
				{
					return new TrialLogic.Status { State = loadedState, StartUtc = startUtc, EndUtc = startUtc, Left = TimeSpan.Zero };
				}
				return TrialLogic.StatusAt(startUtc, lastSeenUtc, now);
			}
		}
	}

	public static bool Active => Current.Active;

	/// <summary>For the activation screen, the workspace and the Store page (all languages are formatted in the page).</summary>
	public static object ForWeb()
	{
		TrialLogic.Status status = Current;
		return new
		{
			active = status.Active,
			ended = !status.Active,
			days = TrialLogic.TrialDays,
			daysLeft = status.DaysLeft,
			hoursLeft = status.HoursLeft,
			endsUtc = status.EndUtc.ToString("o"),
			activated = LicenseSession.IsActive
		};
	}

	/// <summary>
	/// Ends the trial on this device (start set to before the trial length). Never called by the app; CI uses it (through
	/// reflection, tools/uishots "trial") to check the activation screen and the gate after the trial. It can only take
	/// trial time away, never give any.
	/// </summary>
	internal static void EndForTests()
	{
		lock (Gate)
		{
			DateTime now = DateTime.UtcNow;
			DateTime start = now - TrialLogic.Length - TimeSpan.FromHours(1);
			Save(start, now, DeviceId());
			loaded = false;
		}
		Load();
	}

	private static DateTime Max(DateTime a, DateTime b)
	{
		return a > b ? a : b;
	}

	private static string DeviceId()
	{
		try
		{
			return LicenseControl.GetHWID() ?? "";
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static void Save(DateTime start, DateTime lastSeen, string device)
	{
		string record = TrialLogic.Format(start, lastSeen, device);
		try
		{
			Directory.CreateDirectory(LicenseConstants.licenseFolderPath);
			Utils.WriteAllTextAtomic(FilePath, record + Environment.NewLine);
		}
		catch (Exception ex)
		{
			Utils.LogError("Trial.SaveFile", ex);
		}
		try
		{
			using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath);
			key?.SetValue(RegistryValue, record, RegistryValueKind.String);
		}
		catch (Exception ex)
		{
			Utils.LogError("Trial.SaveRegistry", ex);
		}
	}

	private static string ReadFile()
	{
		try
		{
			return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string ReadRegistry()
	{
		try
		{
			using RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath);
			return key?.GetValue(RegistryValue) as string;
		}
		catch (Exception)
		{
			return null;
		}
	}
}
