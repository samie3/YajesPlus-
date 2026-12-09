using System;
using System.Diagnostics;

namespace HelloWhats;

public class _Config
{
	public static void KillChromeDriverProcess()
	{
		if (Utils.Driver != null)
		{
			try
			{
				Utils.Driver.Close();
				Utils.Driver.Dispose();
				Utils.Driver.Quit();
				Utils.Driver = null;
			}
			catch (Exception)
			{
			}
		}
		Process[] processesByName = Process.GetProcessesByName("chromedriver");
		foreach (Process process in processesByName)
		{
			try
			{
				process.Kill();
			}
			catch (Exception)
			{
			}
		}
	}
}
