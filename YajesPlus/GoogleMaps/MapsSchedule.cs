using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace YajesPlus.GoogleMaps;

internal static class MapsSchedule
{
	public const string TaskName = "YajesPlus Daily Maps";
	private const string TimeSettingKey = "daily.time";
	private const string DefaultTime = "09:00";

	public static MapsScheduleState Read(MapsStore store)
	{
		string time = store.GetSetting(TimeSettingKey);
		return new MapsScheduleState
		{
			Enabled = TaskExists(),
			Time = string.IsNullOrEmpty(time) ? DefaultTime : time
		};
	}

	public static void Apply(MapsStore store, bool enabled, TimeSpan time)
	{
		if (!enabled)
		{
			if (TaskExists())
			{
				RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", MapsJobRules.Text("The daily refresh could not be removed.", "تعذر إلغاء التحديث اليومي."));
			}
			return;
		}

		string xmlPath = Path.Combine(Path.GetTempPath(), "yajesplus-daily-" + Guid.NewGuid().ToString("N") + ".xml");
		File.WriteAllText(xmlPath, BuildTaskXml(AppPackage.LaunchPath, time), Encoding.Unicode);
		try
		{
			RunSchtasks("/Create /TN \"" + TaskName + "\" /XML \"" + xmlPath + "\" /F", MapsJobRules.Text("The daily refresh could not be scheduled.", "تعذر جدولة التحديث اليومي."));
		}
		finally
		{
			try
			{
				File.Delete(xmlPath);
			}
			catch (IOException)
			{
			}
		}
		store.SetSetting(TimeSettingKey, time.ToString(@"hh\:mm"));
	}

	private static bool TaskExists()
	{
		string output;
		return RunSchtasksRaw("/Query /TN \"" + TaskName + "\"", out output) == 0;
	}

	private static void RunSchtasks(string arguments, string failure)
	{
		string output;
		if (RunSchtasksRaw(arguments, out output) != 0)
		{
			throw new InvalidOperationException(failure + " " + output.Trim());
		}
	}

	private static int RunSchtasksRaw(string arguments, out string output)
	{
		ProcessStartInfo info = new ProcessStartInfo("schtasks.exe", arguments)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		using (Process process = Process.Start(info))
		{
			string stdout = process.StandardOutput.ReadToEnd();
			string stderr = process.StandardError.ReadToEnd();
			process.WaitForExit(60000);
			output = (stdout + " " + stderr).Trim();
			return process.ExitCode;
		}
	}

	private static string BuildTaskXml(string exePath, TimeSpan time)
	{
		string user = WindowsIdentity.GetCurrent().Name;
		string start = DateTime.Today.Add(time).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
		// Packaged (Microsoft Store): exePath is the execution alias in %LOCALAPPDATA%\Microsoft\WindowsApps, which keeps
		// working across Store updates; the app restores its own working directory at start.
		string workingDirectory = AppPackage.IsPackaged ? Path.GetTempPath() : Path.GetDirectoryName(exePath) ?? "";
		return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n"
			+ "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n"
			+ "  <RegistrationInfo>\r\n"
			+ "    <Description>Yajes Plus daily Google Maps refresh. Re-runs saved jobs and merges results without duplicates.</Description>\r\n"
			+ "  </RegistrationInfo>\r\n"
			+ "  <Triggers>\r\n"
			+ "    <CalendarTrigger>\r\n"
			+ "      <StartBoundary>" + start + "</StartBoundary>\r\n"
			+ "      <Enabled>true</Enabled>\r\n"
			+ "      <ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay>\r\n"
			+ "    </CalendarTrigger>\r\n"
			+ "  </Triggers>\r\n"
			+ "  <Principals>\r\n"
			+ "    <Principal id=\"Author\">\r\n"
			+ "      <UserId>" + SecurityElement.Escape(user) + "</UserId>\r\n"
			+ "      <LogonType>InteractiveToken</LogonType>\r\n"
			+ "      <RunLevel>LeastPrivilege</RunLevel>\r\n"
			+ "    </Principal>\r\n"
			+ "  </Principals>\r\n"
			+ "  <Settings>\r\n"
			+ "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n"
			+ "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n"
			+ "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n"
			+ "    <AllowHardTerminate>true</AllowHardTerminate>\r\n"
			+ "    <StartWhenAvailable>true</StartWhenAvailable>\r\n"
			+ "    <RunOnlyIfNetworkAvailable>true</RunOnlyIfNetworkAvailable>\r\n"
			+ "    <IdleSettings>\r\n"
			+ "      <StopOnIdleEnd>false</StopOnIdleEnd>\r\n"
			+ "      <RestartOnIdle>false</RestartOnIdle>\r\n"
			+ "    </IdleSettings>\r\n"
			+ "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n"
			+ "    <Enabled>true</Enabled>\r\n"
			+ "    <Hidden>false</Hidden>\r\n"
			+ "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n"
			+ "    <WakeToRun>false</WakeToRun>\r\n"
			+ "    <ExecutionTimeLimit>PT6H</ExecutionTimeLimit>\r\n"
			+ "    <Priority>7</Priority>\r\n"
			+ "  </Settings>\r\n"
			+ "  <Actions Context=\"Author\">\r\n"
			+ "    <Exec>\r\n"
			+ "      <Command>" + SecurityElement.Escape(exePath) + "</Command>\r\n"
			+ "      <Arguments>--maps-daily</Arguments>\r\n"
			+ "      <WorkingDirectory>" + SecurityElement.Escape(workingDirectory) + "</WorkingDirectory>\r\n"
			+ "    </Exec>\r\n"
			+ "  </Actions>\r\n"
			+ "</Task>\r\n";
	}
}
