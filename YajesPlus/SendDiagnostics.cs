using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using WASender;

namespace YajesPlus;

/// <summary>
/// Hidden diagnostic log of the WhatsApp sending steps (page loaded, QR shown, signed in, wa-js loaded, number check,
/// each send and its result), so a failure on a customer's PC can be read afterwards. Not shown in the app.
///
/// File: <c>send-diagnostics.log</c> in the app's logs folder (the folder the other process logs use,
/// <c>Config.GetProcessLoggerFolderPath()</c>), else <c>%LocalAppData%\YajesPlus\logs</c>. One line per step, written
/// immediately (survives a crash), about 2 MB then rotated to <c>send-diagnostics.1.log</c>.
/// Privacy: never the message text; phone numbers are shortened to their first 4 and last 3 digits.
/// </summary>
internal static class SendDiagnostics
{
	private const long MaxBytes = 2 * 1024 * 1024;

	private static readonly object Gate = new object();

	private static string path;

	internal static string FilePath
	{
		get
		{
			if (path != null)
			{
				return path;
			}
			string folder = null;
			try
			{
				folder = Config.GetProcessLoggerFolderPath();
			}
			catch (Exception)
			{
			}
			if (string.IsNullOrWhiteSpace(folder))
			{
				folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "logs");
			}
			path = Path.Combine(folder, "send-diagnostics.log");
			return path;
		}
	}

	/// <summary>"9665…588": enough to tell recipients apart in the log, not the whole number.</summary>
	internal static string Mask(string number)
	{
		string text = number ?? "";
		int at = text.IndexOf('@');
		string suffix = at >= 0 ? text.Substring(at) : "";
		string digits = Regex.Replace(at >= 0 ? text.Substring(0, at) : text, "[^0-9]", "");
		if (digits.Length <= 7)
		{
			return new string('*', digits.Length) + suffix;
		}
		return digits.Substring(0, 4) + "…" + digits.Substring(digits.Length - 3) + suffix;
	}

	internal static void Write(string area, string message)
	{
		try
		{
			string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + area + "] " + (message ?? "").Replace("\r", " ").Replace("\n", " ") + Environment.NewLine;
			lock (Gate)
			{
				string file = FilePath;
				string folder = Path.GetDirectoryName(file);
				if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
				{
					Directory.CreateDirectory(folder);
				}
				FileInfo info = new FileInfo(file);
				if (info.Exists && info.Length > MaxBytes)
				{
					string old = Path.Combine(folder ?? "", "send-diagnostics.1.log");
					if (File.Exists(old))
					{
						File.Delete(old);
					}
					File.Move(file, old);
				}
				File.AppendAllText(file, line, new UTF8Encoding(false));
			}
		}
		catch (Exception)
		{
			// Diagnostics must never break sending.
		}
	}
}
