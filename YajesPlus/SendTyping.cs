using System;
using System.IO;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

/// <summary>
/// 1.0.19: optional "typing…" shown in the chat for a few seconds before each message sent through wa-js
/// (WPP.chat.markIsComposing, see wa\wa-bridge.js). Settings > Sending, saved as "typingIndicator" in the general
/// settings file. OFF unless the user turns it on. It only adds a short wait before a send; when it cannot be shown the
/// message is sent as before.
/// </summary>
internal static class SendTyping
{
	public const int MinMs = 1500;

	public const int MaxMs = 8000;

	private static readonly object sync = new object();

	private static readonly Random random = new Random();

	private static bool cachedEnabled;

	private static DateTime cachedStamp = DateTime.MinValue;

	private static DateTime checkedAt = DateTime.MinValue;

	/// <summary>True when the user turned "typing before each message" on (re-read when the settings file changes).</summary>
	public static bool Enabled
	{
		get
		{
			DateTime now = DateTime.UtcNow;
			lock (sync)
			{
				if (now - checkedAt < TimeSpan.FromSeconds(2))
				{
					return cachedEnabled;
				}
				checkedAt = now;
			}
			bool enabled = false;
			try
			{
				string path = Config.GetGeneralSettingsFilePath();
				DateTime stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
				lock (sync)
				{
					if (stamp == cachedStamp)
					{
						return cachedEnabled;
					}
				}
				if (stamp != DateTime.MinValue)
				{
					enabled = JObject.Parse(File.ReadAllText(path)).Value<bool?>("typingIndicator") == true;
				}
				lock (sync)
				{
					cachedStamp = stamp;
					cachedEnabled = enabled;
				}
			}
			catch (Exception)
			{
				lock (sync)
				{
					cachedEnabled = false;
				}
				return false;
			}
			return enabled;
		}
	}

	public static void Invalidate()
	{
		lock (sync)
		{
			checkedAt = DateTime.MinValue;
			cachedStamp = DateTime.MinValue;
		}
	}

	/// <summary>How long to show "typing…" before a message of this length: 0 when the option is off, otherwise about
	/// 1.5 s plus 45 ms per character (about 200 characters a minute when the text is long), at most 8 s, give or take
	/// 15 % so it never looks timed.</summary>
	public static int ForText(string text)
	{
		if (!Enabled)
		{
			return 0;
		}
		double ms = MinMs + (text ?? "").Length * 45.0;
		double jitter;
		lock (sync)
		{
			jitter = 0.85 + random.NextDouble() * 0.3;
		}
		return Clamp((int)Math.Round(Math.Min(ms, MaxMs) * jitter));
	}

	/// <summary>0 stays 0 (no typing); anything else is kept between 0.5 s and 15 s, as the bridge does.</summary>
	public static int Clamp(int ms)
	{
		return ms <= 0 ? 0 : Math.Max(500, Math.Min(15000, ms));
	}
}
