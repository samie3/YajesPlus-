using System;
using System.IO;
using System.Text;
using WASender;

namespace HelloWhats.GoogleMaps;

internal static class MapsLog
{
	private const long MaxBytes = 5L * 1024 * 1024;
	private const int KeptFiles = 3;
	private static readonly object Gate = new object();

	public static void Write(string area, string message)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			return;
		}
		string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + area + "] " + message.TrimEnd() + Environment.NewLine;
		lock (Gate)
		{
			try
			{
				string path = Path.Combine(Config.GetProcessLoggerFolderPath(), "maps-engine.log");
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
				{
					Rotate(path);
				}
				File.AppendAllText(path, line, Encoding.UTF8);
			}
			catch (Exception)
			{
				WriteFallback(line);
			}
		}
	}

	private static void WriteFallback(string line)
	{
		try
		{
			string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus");
			Directory.CreateDirectory(folder);
			File.AppendAllText(Path.Combine(folder, "maps-fallback.log"), line, Encoding.UTF8);
		}
		catch (Exception)
		{
		}
	}

	private static void Rotate(string path)
	{
		string oldest = path + "." + KeptFiles;
		if (File.Exists(oldest))
		{
			File.Delete(oldest);
		}
		for (int index = KeptFiles - 1; index >= 1; index--)
		{
			string source = path + "." + index;
			if (File.Exists(source))
			{
				File.Move(source, path + "." + (index + 1));
			}
		}
		File.Move(path, path + ".1");
	}
}
