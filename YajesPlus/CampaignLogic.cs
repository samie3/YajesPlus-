using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// The one sending pace used by contact campaigns, group campaigns and Broadcast Studio. It is chosen in
/// Settings as a preset (safe, normal, fast) or as custom values, and saved to sending-pace.json.
/// All values are seconds except <see cref="PauseEvery"/>, which counts messages.
/// </summary>
public sealed class SendingPace
{
	public const string Safe = "safe";

	public const string Normal = "normal";

	public const string Fast = "fast";

	public const string Custom = "custom";

	public const string FileName = "sending-pace.json";

	public const int MaxSeconds = 3600;

	public const int MaxPauseEvery = 1000;

	[JsonProperty("preset")]
	public string Preset { get; set; } = Safe;

	[JsonProperty("waitFrom")]
	public int WaitFrom { get; set; }

	[JsonProperty("waitTo")]
	public int WaitTo { get; set; }

	[JsonProperty("pauseEvery")]
	public int PauseEvery { get; set; }

	[JsonProperty("pauseFrom")]
	public int PauseFrom { get; set; }

	[JsonProperty("pauseTo")]
	public int PauseTo { get; set; }

	public static readonly string[] Presets = { Safe, Normal, Fast };

	public static SendingPace FromPreset(string preset)
	{
		switch ((preset ?? "").Trim().ToLowerInvariant())
		{
		case Safe:
			return new SendingPace { Preset = Safe, WaitFrom = 25, WaitTo = 45, PauseEvery = 10, PauseFrom = 300, PauseTo = 600 };
		case Fast:
			return new SendingPace { Preset = Fast, WaitFrom = 6, WaitTo = 12, PauseEvery = 40, PauseFrom = 60, PauseTo = 120 };
		default:
			return new SendingPace { Preset = Normal, WaitFrom = 12, WaitTo = 25, PauseEvery = 20, PauseFrom = 120, PauseTo = 300 };
		}
	}

	public static SendingPace CreateCustom(int waitFrom, int waitTo, int pauseEvery, int pauseFrom, int pauseTo)
	{
		SendingPace pace = new SendingPace { Preset = Custom, WaitFrom = waitFrom, WaitTo = waitTo, PauseEvery = pauseEvery, PauseFrom = pauseFrom, PauseTo = pauseTo };
		pace.Normalize();
		return pace;
	}

	/// <summary>Presets always carry their own values, so an edited file cannot make "safe" fast. Custom values
	/// are clamped: waits and breaks of at least 1 second, "to" never below "from".</summary>
	public SendingPace Normalize()
	{
		string preset = (Preset ?? "").Trim().ToLowerInvariant();
		if (preset != Custom)
		{
			SendingPace fixedPace = FromPreset(preset);
			Preset = fixedPace.Preset;
			WaitFrom = fixedPace.WaitFrom;
			WaitTo = fixedPace.WaitTo;
			PauseEvery = fixedPace.PauseEvery;
			PauseFrom = fixedPace.PauseFrom;
			PauseTo = fixedPace.PauseTo;
			return this;
		}
		Preset = Custom;
		WaitFrom = Clamp(WaitFrom, 1, MaxSeconds);
		WaitTo = Clamp(WaitTo, WaitFrom, MaxSeconds);
		PauseEvery = Clamp(PauseEvery, 1, MaxPauseEvery);
		PauseFrom = Clamp(PauseFrom, 1, MaxSeconds);
		PauseTo = Clamp(PauseTo, PauseFrom, MaxSeconds);
		return this;
	}

	public static SendingPace Load(string path)
	{
		try
		{
			if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
			{
				SendingPace pace = JsonConvert.DeserializeObject<SendingPace>(File.ReadAllText(path));
				if (pace != null)
				{
					return pace.Normalize();
				}
			}
		}
		catch (Exception)
		{
		}
		// New installs and new campaigns start on the careful (safest) pace until the user picks another one.
		return FromPreset(Safe);
	}

	public void Save(string path)
	{
		Normalize();
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder))
		{
			Directory.CreateDirectory(folder);
		}
		string temp = path + ".new";
		File.WriteAllText(temp, JsonConvert.SerializeObject(this, Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(path))
		{
			File.Replace(temp, path, null);
		}
		else
		{
			File.Move(temp, path);
		}
	}

	/// <summary>The campaign settings the run views read (contacts and groups).</summary>
	public SingleSettingModel ToSettings()
	{
		Normalize();
		return new SingleSettingModel
		{
			delayAfterEveryMessageFrom = WaitFrom,
			delayAfterEveryMessageTo = WaitTo,
			delayAfterMessages = PauseEvery,
			delayAfterMessagesFrom = PauseFrom,
			delayAfterMessagesTo = PauseTo
		};
	}

	/// <summary>Random wait in milliseconds between two messages, inclusive of both ends.</summary>
	public static int WaitMilliseconds(SingleSettingModel settings, Random random = null)
	{
		if (settings == null)
		{
			return 0;
		}
		return RandomMilliseconds(settings.delayAfterEveryMessageFrom, settings.delayAfterEveryMessageTo, random);
	}

	/// <summary>The longer break taken after every <c>delayAfterMessages</c> recipients, in milliseconds.</summary>
	public static int PauseMilliseconds(SingleSettingModel settings, Random random = null)
	{
		if (settings == null)
		{
			return 0;
		}
		return RandomMilliseconds(settings.delayAfterMessagesFrom, settings.delayAfterMessagesTo, random);
	}

	/// <summary>True when the break is due after <paramref name="sentSoFar"/> recipients.</summary>
	public static bool PauseDue(SingleSettingModel settings, int sentSoFar)
	{
		return settings != null && settings.delayAfterMessages > 0 && sentSoFar > 0 && sentSoFar % settings.delayAfterMessages == 0;
	}

	private static readonly Random sharedRandom = new Random();

	public static int RandomMilliseconds(int fromSeconds, int toSeconds, Random random = null)
	{
		int from = Clamp(fromSeconds, 0, MaxSeconds) * 1000;
		int to = Math.Max(from, Clamp(toSeconds, 0, MaxSeconds) * 1000);
		Random source = random ?? sharedRandom;
		lock (source)
		{
			return source.Next(from, to + 1);
		}
	}

	private static int Clamp(int value, int min, int max)
	{
		return Math.Max(min, Math.Min(max, value));
	}

	/// <summary>An Arabic count with the right noun form: 1 and 2 use their own words, 3 to 10 the plural,
	/// 11 and up the singular. Digits stay Latin.</summary>
	public static string ArabicCount(int count, string one, string two, string few, string many)
	{
		if (count == 1)
		{
			return one;
		}
		if (count == 2)
		{
			return two;
		}
		int rest = count % 100;
		return count.ToString(CultureInfo.InvariantCulture) + " " + (rest >= 3 && rest <= 10 ? few : many);
	}
}

/// <summary>How a schedule repeats. Rules live in campaign-repeat.json next to the settings, keyed by the
/// schedule id. When a repeating schedule starts, the next occurrence is added as a new pending schedule
/// with the same campaign, so each run keeps its own report.</summary>
public static class CampaignRepeat
{
	public const string Once = "once";

	public const string Daily = "daily";

	public const string Weekly = "weekly";

	public const string FileName = "campaign-repeat.json";

	public static string Normalize(string repeat)
	{
		string value = (repeat ?? "").Trim().ToLowerInvariant();
		return value == Daily || value == Weekly ? value : Once;
	}

	/// <summary>The first occurrence after <paramref name="now"/> that keeps the clock time of
	/// <paramref name="last"/>.</summary>
	public static DateTime NextOccurrence(DateTime last, string repeat, DateTime now)
	{
		int days = Normalize(repeat) == Weekly ? 7 : 1;
		DateTime next = last.AddDays(days);
		while (next <= now.AddMinutes(1))
		{
			next = next.AddDays(days);
		}
		return next;
	}

	public static Dictionary<string, string> Load(string path)
	{
		Dictionary<string, string> rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
			{
				JObject json = JObject.Parse(File.ReadAllText(path));
				foreach (JProperty property in json.Properties())
				{
					string repeat = Normalize(Convert.ToString(property.Value));
					if (repeat != Once && !string.IsNullOrWhiteSpace(property.Name))
					{
						rules[property.Name] = repeat;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return rules;
	}

	public static void Save(string path, Dictionary<string, string> rules)
	{
		JObject json = new JObject();
		foreach (KeyValuePair<string, string> rule in rules.OrderBy(item => item.Key, StringComparer.Ordinal))
		{
			json[rule.Key] = rule.Value;
		}
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder))
		{
			Directory.CreateDirectory(folder);
		}
		Utils.WriteAllTextAtomic(path, json.ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}
}

/// <summary>What the launch panel on the Campaigns page sends to start or schedule a campaign.</summary>
public sealed class CampaignLaunchRequest
{
	public string Audience { get; private set; } = "contacts";

	public string Name { get; private set; } = "";

	public List<string> Accounts { get; private set; } = new List<string>();

	public bool Rotate { get; private set; } = true;

	public int SwitchEvery { get; private set; } = 10;

	public bool SafeMode { get; private set; }

	public bool Later { get; private set; }

	public DateTime At { get; private set; }

	public string Repeat { get; private set; } = CampaignRepeat.Once;

	/// <summary>1.0.23: Windows time zone id the time was picked in ("" = the PC's zone). <see cref="At"/> is always the
	/// PC's local time (what the vendor schedule table keeps); <see cref="AtUtc"/> is the same moment in UTC.</summary>
	public string TimeZone { get; private set; } = "";

	public DateTime AtUtc { get; private set; }

	public bool IsGroups => Audience == "groups";

	/// <summary>Reads and checks the panel's values. Throws <see cref="InvalidOperationException"/> with a
	/// message the user can act on.</summary>
	public static CampaignLaunchRequest Parse(JObject payload, DateTime now, bool arabic)
	{
		payload = payload ?? new JObject();
		CampaignLaunchRequest request = new CampaignLaunchRequest();
		request.Audience = payload.Value<string>("audience") == "groups" ? "groups" : "contacts";
		request.Name = (payload.Value<string>("name") ?? "").Trim();
		if (request.Name.Length > 80)
		{
			request.Name = request.Name.Substring(0, 80).Trim();
		}
		if (request.Name.Length == 0)
		{
			request.Name = DefaultName(now, arabic);
		}
		if (payload["accounts"] is JArray accounts)
		{
			request.Accounts = accounts.Select(item => Convert.ToString(item)?.Trim() ?? "").Where(item => item.Length > 0).Distinct(StringComparer.Ordinal).ToList();
		}
		request.Rotate = payload.Value<bool?>("rotate") ?? true;
		request.SwitchEvery = Math.Max(1, Math.Min(1000, payload.Value<int?>("switchEvery") ?? 10));
		request.SafeMode = payload.Value<bool?>("safeMode") ?? false;
		request.Later = string.Equals(payload.Value<string>("when"), "later", StringComparison.OrdinalIgnoreCase);
		request.Repeat = request.Later ? CampaignRepeat.Normalize(payload.Value<string>("repeat")) : CampaignRepeat.Once;
		if (request.Later)
		{
			string text = (payload.Value<string>("at") ?? "").Trim();
			if (!DateTime.TryParseExact(text, new[] { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime at))
			{
				throw new InvalidOperationException(arabic ? "اختر تاريخ ووقت الإرسال." : "Choose the date and time to send.");
			}
			string zoneId = (payload.Value<string>("timeZone") ?? "").Trim();
			TimeZoneInfo zone = ScheduleBook.Zone(zoneId);
			DateTime wall = new DateTime(at.Year, at.Month, at.Day, at.Hour, at.Minute, 0);
			DateTime atUtc = ScheduleBook.ToUtc(wall, zone);
			DateTime local = new DateTime(ScheduleBook.ToWall(atUtc, TimeZoneInfo.Local).Ticks, DateTimeKind.Unspecified);
			if (local <= now)
			{
				throw new InvalidOperationException(arabic ? "اختر وقتًا لاحقًا للإرسال." : "Choose a time later than now.");
			}
			request.TimeZone = zone.Id;
			request.AtUtc = atUtc;
			request.At = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0);
		}
		return request;
	}

	public static string DefaultName(DateTime now, bool arabic)
	{
		string stamp = now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
		return (arabic ? "حملة " : "Campaign ") + stamp;
	}
}

/// <summary>Attachment types offered in the composer and how each maps to what the run views send.</summary>
public static class CampaignAttachments
{
	public const string Image = "image";

	public const string Video = "video";

	public const string Document = "document";

	public const string Audio = "audio";

	private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };

	private static readonly string[] VideoExtensions = { ".mp4", ".3gp", ".mov" };

	private static readonly string[] AudioExtensions = { ".ogg", ".opus", ".mp3", ".m4a", ".aac", ".wav" };

	public static string NormalizeKind(string kind)
	{
		string value = (kind ?? "").Trim().ToLowerInvariant();
		return value == Video || value == Document || value == Audio ? value : Image;
	}

	public static string Filter(string kind, bool arabic)
	{
		string all = "|" + (arabic ? "كل الملفات" : "All files") + " (*.*)|*.*";
		switch (NormalizeKind(kind))
		{
		case Video:
			return (arabic ? "الفيديو" : "Videos") + " (*.mp4;*.3gp;*.mov)|*.mp4;*.3gp;*.mov";
		case Audio:
			return (arabic ? "الملفات الصوتية" : "Audio files") + " (*.ogg;*.mp3;*.m4a;*.aac;*.wav)|*.ogg;*.opus;*.mp3;*.m4a;*.aac;*.wav";
		case Document:
			return (arabic ? "المستندات" : "Documents") + " (*.pdf;*.docx;*.xlsx;*.pptx;*.txt;*.zip)|*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.csv;*.ppt;*.pptx;*.txt;*.zip;*.rar" + all;
		default:
			return (arabic ? "الصور" : "Images") + " (*.jpg;*.png;*.webp;*.gif)|*.jpg;*.jpeg;*.png;*.gif;*.webp;*.bmp";
		}
	}

	/// <summary>What the composer shows for a file: image, video, audio or document.</summary>
	public static string DisplayKind(string path, string type)
	{
		string extension = (Path.GetExtension(path ?? "") ?? "").ToLowerInvariant();
		if (string.Equals(type, Audio, StringComparison.OrdinalIgnoreCase) || AudioExtensions.Contains(extension))
		{
			return Audio;
		}
		if (ImageExtensions.Contains(extension))
		{
			return Image;
		}
		if (VideoExtensions.Contains(extension))
		{
			return Video;
		}
		return Document;
	}

	/// <summary>Contacts send audio through the voice path (type "audio"). The group run view has no separate
	/// audio path: it sends .ogg as a voice note from the media path and other audio as a file.</summary>
	public static FilesModel Create(string path, string kind, bool groups)
	{
		bool audio = NormalizeKind(kind) == Audio || DisplayKind(path, null) == Audio;
		return new FilesModel
		{
			Id = Guid.NewGuid().ToString(),
			filePath = path,
			fileName = Path.GetFileName(path),
			Caption = "",
			attachWithMainMessage = false,
			type = audio && !groups ? StaticMethods.audio : StaticMethods.media
		};
	}

	/// <summary>Voice notes have no caption in WhatsApp.</summary>
	public static bool SupportsCaption(FilesModel file)
	{
		return file != null && DisplayKind(file.filePath, file.type) != Audio;
	}
}
