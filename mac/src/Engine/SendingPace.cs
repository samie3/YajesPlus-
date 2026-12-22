using System;

namespace YajesPlus.Mac;

/// <summary>
/// The sending pace presets. The numbers are the Windows app's (YajesPlus/CampaignLogic.cs SendingPace.FromPreset);
/// the Mac engine tests read that file and fail when the two drift apart. Careful ("safe") is the default.
/// </summary>
public sealed class SendingPace
{
	public const string Safe = "safe";

	public const string Normal = "normal";

	public const string Fast = "fast";

	public string Preset { get; private set; } = Safe;

	/// <summary>Wait between two recipients, in seconds (random between From and To).</summary>
	public int WaitFrom { get; private set; }

	public int WaitTo { get; private set; }

	/// <summary>A longer break after every PauseEvery recipients, in seconds (random between From and To).</summary>
	public int PauseEvery { get; private set; }

	public int PauseFrom { get; private set; }

	public int PauseTo { get; private set; }

	public static SendingPace FromPreset(string preset)
	{
		switch ((preset ?? "").Trim().ToLowerInvariant())
		{
		case Safe:
			return new SendingPace { Preset = Safe, WaitFrom = 25, WaitTo = 45, PauseEvery = 10, PauseFrom = 300, PauseTo = 600 };
		case Fast:
			return new SendingPace { Preset = Fast, WaitFrom = 6, WaitTo = 12, PauseEvery = 40, PauseFrom = 60, PauseTo = 120 };
		case Normal:
			return new SendingPace { Preset = Normal, WaitFrom = 12, WaitTo = 25, PauseEvery = 20, PauseFrom = 120, PauseTo = 300 };
		default:
			return FromPreset(Safe);
		}
	}

	/// <summary>For tests only: a pace in milliseconds-scale seconds.</summary>
	internal static SendingPace Custom(int waitFrom, int waitTo, int pauseEvery, int pauseFrom, int pauseTo)
	{
		return new SendingPace { Preset = "custom", WaitFrom = waitFrom, WaitTo = waitTo, PauseEvery = pauseEvery, PauseFrom = pauseFrom, PauseTo = pauseTo };
	}

	public object View()
	{
		return new { preset = Preset, waitFrom = WaitFrom, waitTo = WaitTo, pauseEvery = PauseEvery, pauseFrom = PauseFrom, pauseTo = PauseTo };
	}

	/// <summary>Estimated seconds for a number of sends (same formula as the Windows review: average wait + 4 s per send).</summary>
	public long EstimateSeconds(int sends)
	{
		double wait = (WaitFrom + WaitTo) / 2.0 + 4.0;
		double pause = (PauseFrom + PauseTo) / 2.0;
		int pauses = PauseEvery > 0 && sends > 0 ? (sends - 1) / PauseEvery : 0;
		return (long)Math.Round(sends * wait + pauses * pause);
	}
}
