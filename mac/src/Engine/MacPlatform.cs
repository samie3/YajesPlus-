using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace YajesPlus.Mac;

/// <summary>Small macOS helpers through the system's own command line tools (open, pbpaste, defaults, ioreg).</summary>
public static class MacPlatform
{
	/// <summary>Runs a tool and returns what it printed ("" when it failed or is missing).</summary>
	public static string Run(string file, string arguments, int timeoutMs = 5000)
	{
		try
		{
			ProcessStartInfo info = new ProcessStartInfo(file, arguments)
			{
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true,
				StandardOutputEncoding = Encoding.UTF8
			};
			using Process process = Process.Start(info);
			if (process == null)
			{
				return "";
			}
			string output = process.StandardOutput.ReadToEnd();
			process.WaitForExit(timeoutMs);
			return output ?? "";
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static bool? arabic;

	/// <summary>True when the Mac's first preferred language is Arabic (System Settings &gt; Language &amp; Region).</summary>
	public static bool SystemPrefersArabic()
	{
		if (arabic.HasValue)
		{
			return arabic.Value;
		}
		bool result = false;
		if (MacPaths.IsMac)
		{
			string languages = Run("/usr/bin/defaults", "read -g AppleLanguages");
			foreach (string line in languages.Split('\n'))
			{
				string item = line.Trim().Trim('(', ')', ',', '"', ' ');
				if (item.Length >= 2)
				{
					result = item.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
					break;
				}
			}
		}
		else
		{
			result = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
		}
		arabic = result;
		return result;
	}

	public static string ReadClipboard()
	{
		return MacPaths.IsMac ? Run("/usr/bin/pbpaste", "") : (Environment.GetEnvironmentVariable("YAJES_TEST_CLIPBOARD") ?? "");
	}

	/// <summary>Opens a web page (http/https) or the support mail address; nothing else.</summary>
	public static void OpenUrl(string url)
	{
		if (!Uri.TryCreate(url ?? "", UriKind.Absolute, out Uri target))
		{
			return;
		}
		bool supportMail = target.Scheme == Uri.UriSchemeMailto && string.Equals(target.UserInfo + "@" + target.Host, AppLinks.SupportEmail, StringComparison.OrdinalIgnoreCase);
		if (!supportMail && target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps)
		{
			return;
		}
		Open(target.AbsoluteUri);
	}

	public static void Open(string pathOrUrl)
	{
		try
		{
			ProcessStartInfo info = new ProcessStartInfo(MacPaths.IsMac ? "/usr/bin/open" : "xdg-open") { UseShellExecute = false, CreateNoWindow = true };
			info.ArgumentList.Add(pathOrUrl);
			Process.Start(info)?.Dispose();
		}
		catch (Exception ex)
		{
			MacLog.Error("open", ex);
		}
	}

	/// <summary>A stable id for this Mac (SHA-1 of the hardware UUID), used like the Windows machine id in the licence
	/// check. Never the raw UUID.</summary>
	public static string MachineId()
	{
		string source = "";
		if (MacPaths.IsMac)
		{
			string ioreg = Run("/usr/sbin/ioreg", "-rd1 -c IOPlatformExpertDevice");
			foreach (string line in ioreg.Split('\n'))
			{
				if (line.Contains("IOPlatformUUID"))
				{
					int eq = line.IndexOf('=');
					source = eq >= 0 ? line.Substring(eq + 1).Trim().Trim('"') : line;
					break;
				}
			}
		}
		else if (File.Exists("/etc/machine-id"))
		{
			source = File.ReadAllText("/etc/machine-id").Trim();
		}
		if (source.Length == 0)
		{
			source = Environment.MachineName + "|" + Environment.UserName;
		}
		using SHA1 sha1 = SHA1.Create();
		byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes("mac:" + source));
		StringBuilder text = new StringBuilder();
		foreach (byte b in hash)
		{
			text.Append(b.ToString("x2"));
		}
		return text.ToString();
	}
}
