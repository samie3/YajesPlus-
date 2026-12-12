using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using WASender;

namespace HelloWhats;

public static class PhoneRules
{
	private static readonly object sync = new object();

	private static bool loaded;

	private static DateTime cachedStamp = DateTime.MinValue;

	private static DateTime cachedCheckAt = DateTime.MinValue;

	private static readonly TimeSpan checkInterval = TimeSpan.FromSeconds(2);

	private static string cachedCountryCode = "966";

	private static bool cachedAutoPrefix = true;

	public static string CountryCode
	{
		get
		{
			EnsureLoaded();
			return cachedCountryCode;
		}
	}

	public static bool AutoPrefix
	{
		get
		{
			EnsureLoaded();
			return cachedAutoPrefix;
		}
	}

	public static void Invalidate()
	{
		lock (sync)
		{
			loaded = false;
			cachedStamp = DateTime.MinValue;
			cachedCheckAt = DateTime.MinValue;
		}
	}

	public static string NormalizeNumber(string value)
	{
		string input = (value ?? "").Trim();
		if (input.Length == 0)
		{
			return "";
		}
		bool plus = input.StartsWith("+", StringComparison.Ordinal);
		string digits = new string(input.Where(char.IsDigit).ToArray());
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		EnsureLoaded();
		string country = cachedCountryCode;
		if (cachedAutoPrefix)
		{
			if (digits.StartsWith("0", StringComparison.Ordinal) && digits.Length >= 9)
			{
				digits = country + digits.Substring(1);
			}
			else if (digits.Length == 9 && digits.StartsWith("5", StringComparison.Ordinal))
			{
				digits = country + digits;
			}
			else if (digits.Length == 10 && digits.StartsWith("05", StringComparison.Ordinal))
			{
				digits = country + digits.Substring(1);
			}
		}
		if (digits.Length < 6 || digits.Length > 20)
		{
			return "";
		}
		return plus ? "+" + digits : digits;
	}

	private static void EnsureLoaded()
	{
		DateTime now = DateTime.UtcNow;
		lock (sync)
		{
			if (loaded && now - cachedCheckAt < checkInterval)
			{
				return;
			}
			cachedCheckAt = now;
		}
		string path = Config.GetGeneralSettingsFilePath();
		DateTime stamp = DateTime.MinValue;
		try
		{
			if (File.Exists(path))
			{
				stamp = File.GetLastWriteTimeUtc(path);
			}
		}
		catch (Exception)
		{
		}
		lock (sync)
		{
			if (loaded && stamp == cachedStamp)
			{
				return;
			}
			cachedStamp = stamp;
			loaded = true;
			cachedCountryCode = "966";
			cachedAutoPrefix = true;
			try
			{
				if (!File.Exists(path))
				{
					return;
				}
				JObject settings = JObject.Parse(File.ReadAllText(path));
				string country = (settings.Value<string>("countryCode") ?? "").Trim();
				string digits = new string(country.Where(char.IsDigit).ToArray());
				if (digits.Length >= 1 && digits.Length <= 4)
				{
					cachedCountryCode = digits;
				}
				cachedAutoPrefix = settings.Value<bool?>("autoPrefixLocalNumbers") ?? true;
			}
			catch (Exception)
			{
				cachedCountryCode = "966";
				cachedAutoPrefix = true;
			}
		}
	}
}
