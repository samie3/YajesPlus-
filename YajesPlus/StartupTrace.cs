using System;
using System.Diagnostics;
using System.IO;

namespace YajesPlus;

internal static class StartupTrace
{
	private static readonly Stopwatch Watch = Stopwatch.StartNew();

	private static readonly bool Enabled = string.Equals(Environment.GetEnvironmentVariable("YAJES_TRACE"), "1", StringComparison.Ordinal);

	private static readonly object Gate = new object();

	private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "yajes-startup.log");

	public static void Mark(string step)
	{
		if (!Enabled)
		{
			return;
		}
		try
		{
			lock (Gate)
			{
				File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + Watch.ElapsedMilliseconds.ToString().PadLeft(6) + " ms  " + step + Environment.NewLine);
			}
		}
		catch
		{
		}
	}
}
