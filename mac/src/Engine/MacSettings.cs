using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace YajesPlus.Mac;

/// <summary>The Mac app's settings (settings.json in the data folder). Every value has a safe default, so a missing or
/// broken file starts the app as a fresh install would.</summary>
public sealed class MacSettings
{
	private static readonly object sync = new object();

	private static MacSettings current;

	[JsonProperty("language")]
	public string Language { get; set; } = "";

	[JsonProperty("countryCode")]
	public string CountryCode { get; set; } = "966";

	[JsonProperty("autoPrefixLocalNumbers")]
	public bool AutoPrefixLocalNumbers { get; set; } = true;

	[JsonProperty("pace")]
	public string PacePreset { get; set; } = SendingPace.Safe;

	/// <summary>Skip numbers that got a message in the last <see cref="SkipSentDays"/> days (Windows: Safety Center cooldown).</summary>
	[JsonProperty("skipSent")]
	public bool SkipSent { get; set; } = true;

	[JsonProperty("skipSentDays")]
	public int SkipSentDays { get; set; } = 14;

	/// <summary>WhatsApp was linked on this Mac before: connect it in the background when the app opens.</summary>
	[JsonProperty("wasLinked")]
	public bool WasLinked { get; set; }

	[JsonProperty("linkPreview")]
	public bool LinkPreview { get; set; } = true;

	/// <summary>The first message and its four other versions (contacts), as in the Windows composer.</summary>
	[JsonProperty("messages")]
	public string[] Messages { get; set; } = new string[5] { "", "", "", "", "" };

	[JsonIgnore]
	public string CountryCodeDigits
	{
		get
		{
			string digits = new string((CountryCode ?? "").Where(char.IsDigit).ToArray());
			return digits.Length >= 1 && digits.Length <= 4 ? digits : "966";
		}
	}

	[JsonIgnore]
	public bool Arabic => Language == "ar";

	public static MacSettings Current
	{
		get
		{
			lock (sync)
			{
				return current ??= Load();
			}
		}
	}

	/// <summary>For tests: read the settings file again (after the data folder changed).</summary>
	public static void Reload()
	{
		lock (sync)
		{
			current = Load();
		}
	}

	private static MacSettings Load()
	{
		try
		{
			if (File.Exists(MacPaths.SettingsFile))
			{
				MacSettings loaded = JsonConvert.DeserializeObject<MacSettings>(File.ReadAllText(MacPaths.SettingsFile));
				if (loaded != null)
				{
					return loaded.Normalize();
				}
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("settings", ex);
		}
		return new MacSettings().Normalize();
	}

	private MacSettings Normalize()
	{
		if (Language != "ar" && Language != "en")
		{
			Language = "";
		}
		if (Messages == null || Messages.Length != 5)
		{
			string[] fixedMessages = new string[5] { "", "", "", "", "" };
			if (Messages != null)
			{
				for (int i = 0; i < Math.Min(5, Messages.Length); i++)
				{
					fixedMessages[i] = Messages[i] ?? "";
				}
			}
			Messages = fixedMessages;
		}
		PacePreset = SendingPace.FromPreset(PacePreset).Preset;
		SkipSentDays = Math.Max(0, Math.Min(365, SkipSentDays));
		return this;
	}

	/// <summary>Changes the settings and saves them at once.</summary>
	public static void Update(Action<MacSettings> change)
	{
		lock (sync)
		{
			MacSettings settings = current ??= Load();
			change(settings);
			settings.Normalize();
			try
			{
				MacPaths.WriteAtomic(MacPaths.SettingsFile, JsonConvert.SerializeObject(settings, Formatting.Indented));
			}
			catch (Exception ex)
			{
				MacLog.Error("settings.save", ex);
			}
		}
	}
}
