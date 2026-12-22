using System;
using System.IO;
using System.Text.RegularExpressions;

namespace YajesPlus.Mac;

/// <summary>The send log (logs/yajes-mac.log, one file, trimmed at 2 MB). Phone numbers are masked like the Windows
/// SendDiagnostics log.</summary>
public static class MacLog
{
	private static readonly object sync = new object();

	private static readonly Regex Digits = new Regex(@"\+?\d[\d ]{6,}\d", RegexOptions.Compiled);

	public static string FilePath => Path.Combine(MacPaths.LogsFolder, "yajes-mac.log");

	public static string Mask(string number)
	{
		string text = number ?? "";
		if (text.Length <= 5)
		{
			return text;
		}
		return text.Substring(0, Math.Min(4, text.Length - 2)) + new string('•', Math.Max(1, text.Length - 6)) + text.Substring(text.Length - 2);
	}

	public static void Write(string area, string message)
	{
		try
		{
			string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + area + "] " + Digits.Replace(message ?? "", m => Mask(m.Value)) + Environment.NewLine;
			lock (sync)
			{
				string path = FilePath;
				if (File.Exists(path) && new FileInfo(path).Length > 2 * 1024 * 1024)
				{
					File.Move(path, path + ".1", overwrite: true);
				}
				File.AppendAllText(path, line);
			}
			if (Environment.GetEnvironmentVariable("YAJES_LOG_CONSOLE") == "1")
			{
				Console.Error.Write(line);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void Error(string area, Exception ex)
	{
		Write(area, ex.GetType().Name + ": " + ex.Message);
	}
}
