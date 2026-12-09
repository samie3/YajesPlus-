using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using WASender;

namespace HelloWhats;

public class Logger
{
	public string ProcessName { get; set; }

	private List<string> loggHolder { get; set; }

	public Logger(string _processName)
	{
		ProcessName = _processName;
		loggHolder = new List<string>();
	}

	public void WriteLog(string msg)
	{
		loggHolder.Add(msg);
	}

	public string CompleteWithPath()
	{
		try
		{
			string contents = JsonConvert.SerializeObject(loggHolder);
			string text = ProcessName + "_" + Guid.NewGuid().ToString() + ".json";
			string text2 = Config.GetProcessLoggerFolderPath() + "//" + text;
			File.WriteAllText(text2, contents);
			return text2;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public void Complete()
	{
		try
		{
			string contents = JsonConvert.SerializeObject(loggHolder);
			string text = ProcessName + "_" + Guid.NewGuid().ToString() + ".json";
			string path = Config.GetProcessLoggerFolderPath() + "//" + text;
			File.WriteAllText(path, contents);
		}
		catch (Exception)
		{
		}
	}
}
