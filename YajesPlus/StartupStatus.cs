using System;
using System.IO;

namespace YajesPlus;

/// <summary>
/// Always-on, one-file record of how far the last start got, for support and the installer tests:
/// %LOCALAPPDATA%\YajesPlus\startup-status.txt. Begin() clears it at each start; Mark() appends one line
/// ("HH:mm:ss.fff  +ms  step"). Final lines are "activation-ready", "workspace-ready" or "startup-timeout: cause".
/// Never throws.
/// </summary>
internal static class StartupStatus
{
	private static readonly object Gate = new object();

	private static readonly DateTime Started = DateTime.Now;

	/// <summary>How long a loading screen may wait before it shows the "taking too long" message. 60 s; the
	/// installer tests shorten it with YAJES_STARTUP_TIMEOUT (seconds, 5-300).</summary>
	public static int TimeoutMilliseconds
	{
		get
		{
			int seconds;
			if (int.TryParse(Environment.GetEnvironmentVariable("YAJES_STARTUP_TIMEOUT"), out seconds) && seconds >= 5 && seconds <= 300)
			{
				return seconds * 1000;
			}
			return 60000;
		}
	}

	/// <summary>Installer tests only: YAJES_SIMULATE_STARTUP_HANG=1 makes the loading screen wait forever, to prove the timeout message appears.</summary>
	public static bool SimulateHang => Environment.GetEnvironmentVariable("YAJES_SIMULATE_STARTUP_HANG") == "1";

	public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "startup-status.txt");

	public static void Begin(string version)
	{
		Write("start " + version + " pid " + System.Diagnostics.Process.GetCurrentProcess().Id + " cwd " + Environment.CurrentDirectory, append: false);
	}

	public static void Mark(string step)
	{
		Write(step, append: true);
		StartupTrace.Mark(step);
	}

	private static void Write(string step, bool append)
	{
		try
		{
			lock (Gate)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				string line = DateTime.Now.ToString("HH:mm:ss.fff") + "  +" + (int)(DateTime.Now - Started).TotalMilliseconds + "ms  " + step + Environment.NewLine;
				if (append)
				{
					File.AppendAllText(FilePath, line);
				}
				else
				{
					File.WriteAllText(FilePath, line);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
