// WaSender.exe compatibility launcher.
//
// ScheduleChecker.exe is a vendor binary (no source) that starts "<install folder>\WaSender.exe <scheduleId>" when a
// schedule is due. That executable was renamed to YajesPlus.exe, so due schedules never started while the app was
// closed. This tiny launcher keeps the vendor's contract: it starts YajesPlus.exe from its own folder with the same
// arguments and exits at once. It has no UI and references only the .NET Framework.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

[assembly: AssemblyTitle("Yajes Plus schedule launcher")]
[assembly: AssemblyProduct("Yajes Plus")]
[assembly: AssemblyCompany("Yajes")]

internal static class WaSenderShim
{
	private static int Main(string[] args)
	{
		try
		{
			string folder = AppDomain.CurrentDomain.BaseDirectory;
			string app = Path.Combine(folder, "YajesPlus.exe");
			if (!File.Exists(app))
			{
				return 2;
			}
			StringBuilder line = new StringBuilder();
			foreach (string arg in args)
			{
				if (line.Length > 0)
				{
					line.Append(' ');
				}
				line.Append('"').Append((arg ?? "").Replace("\"", "\\\"")).Append('"');
			}
			Process.Start(new ProcessStartInfo(app, line.ToString())
			{
				WorkingDirectory = folder,
				UseShellExecute = false
			});
			return 0;
		}
		catch (Exception)
		{
			return 1;
		}
	}
}
