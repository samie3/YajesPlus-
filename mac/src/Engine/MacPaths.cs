using System;
using System.IO;
using System.Runtime.InteropServices;

namespace YajesPlus.Mac;

/// <summary>Where the Mac app keeps its data: ~/Library/Application Support/YajesPlus (YAJES_DATA_DIR overrides it, for
/// tests). Nothing is written next to the app, so the .app bundle stays unchanged and signable.</summary>
public static class MacPaths
{
	private static string root;

	public static bool IsMac => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

	public static string DataFolder
	{
		get
		{
			if (root != null)
			{
				return root;
			}
			string custom = Environment.GetEnvironmentVariable("YAJES_DATA_DIR");
			string folder;
			if (!string.IsNullOrWhiteSpace(custom))
			{
				folder = custom;
			}
			else if (IsMac)
			{
				folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "YajesPlus");
			}
			else
			{
				folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus");
			}
			Directory.CreateDirectory(folder);
			return root = folder;
		}
	}

	/// <summary>For tests: use another data folder from now on.</summary>
	public static void Override(string folder)
	{
		Directory.CreateDirectory(folder);
		root = folder;
	}

	public static string Sub(params string[] parts)
	{
		string path = Path.Combine(DataFolder, Path.Combine(parts));
		Directory.CreateDirectory(path);
		return path;
	}

	public static string SettingsFile => Path.Combine(DataFolder, "settings.json");

	public static string LicenseFile => Path.Combine(DataFolder, "WASenderOriginalLic.lic");

	/// <summary>Chrome profile of the WhatsApp Web session (the link to the phone lives here).</summary>
	public static string ChromeProfile => Sub("WhatsApp", "Chrome");

	public static string RunsFolder => Sub("runs");

	public static string LogsFolder => Sub("logs");

	public static string SentHistoryFile => Path.Combine(DataFolder, "sent-history.json");

	/// <summary>Writes a file so that a crash leaves either the old or the new content, never half of it.</summary>
	public static void WriteAtomic(string path, string text)
	{
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(folder))
		{
			Directory.CreateDirectory(folder);
		}
		string temp = path + ".new";
		File.WriteAllText(temp, text, new System.Text.UTF8Encoding(false));
		File.Move(temp, path, overwrite: true);
	}
}
