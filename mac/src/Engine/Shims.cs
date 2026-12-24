using System;
using YajesPlus.Mac;

// The Windows app's shared source files (linked into this project) use a few types from its vendor libraries and its
// settings. These are the Mac stand-ins: same names, only what the linked files need.

namespace WASender.Models
{
	/// <summary>A per-recipient column value ({{column}} markers in MessageVariables). The Mac send page has no columns yet.</summary>
	public class ParameterModel
	{
		public string ParameterName { get; set; }

		public string ParameterValue { get; set; }
	}

	/// <summary>An attachment, only copied by MessageVariables.CloneFiles. Attachments are not in the Mac version yet.</summary>
	public class FilesModel
	{
		public string Id { get; set; }

		public string filePath { get; set; }

		public string fileName { get; set; }

		public string Caption { get; set; }

		public string type { get; set; }

		public bool attachWithMainMessage { get; set; }
	}

	/// <summary>The pace values the Windows run views read (CampaignLogic.cs SendingPace.ToSettings, linked).</summary>
	public class SingleSettingModel
	{
		public int delayAfterEveryMessageFrom { get; set; }

		public int delayAfterEveryMessageTo { get; set; }

		public int delayAfterMessages { get; set; }

		public int delayAfterMessagesFrom { get; set; }

		public int delayAfterMessagesTo { get; set; }
	}
}

namespace YajesPlus
{
	/// <summary>Country code and the "local numbers get the country code" rule, read from the Mac settings (the Windows
	/// app reads the same two values from its general settings file). Same rules as YajesPlus/PhoneRules.cs.</summary>
	public static class PhoneRules
	{
		public static string CountryCode => MacSettings.Current.CountryCodeDigits;

		public static bool AutoPrefix => MacSettings.Current.AutoPrefixLocalNumbers;

		public static string NormalizeNumber(string value)
		{
			string input = (value ?? "").Trim();
			if (input.Length == 0)
			{
				return "";
			}
			bool plus = Contacts.PhoneNormalizer.StartsWithPlus(input);
			string digits = Contacts.PhoneNormalizer.Digits(input);
			if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
			{
				digits = digits.Substring(2);
			}
			string country = CountryCode;
			if (AutoPrefix)
			{
				if (digits.StartsWith("0", StringComparison.Ordinal) && digits.Length >= 9)
				{
					digits = country + digits.Substring(1);
				}
				else if (digits.Length == 9 && digits.StartsWith("5", StringComparison.Ordinal))
				{
					digits = country + digits;
				}
			}
			if (digits.Length < 6 || digits.Length > 20)
			{
				return "";
			}
			return plus ? "+" + digits : digits;
		}
	}
}

namespace YajesPlus
{
	/// <summary>The one Windows Utils helper the linked CampaignLogic.cs uses (1.0.26 atomic writes).</summary>
	public static class Utils
	{
		public static void WriteAllTextAtomic(string path, string content, System.Text.Encoding encoding = null)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				return;
			}
			string folder = System.IO.Path.GetDirectoryName(path);
			if (!string.IsNullOrWhiteSpace(folder))
			{
				System.IO.Directory.CreateDirectory(folder);
			}
			string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			System.IO.File.WriteAllText(temp, content ?? "", encoding ?? new System.Text.UTF8Encoding(false));
			System.IO.File.Move(temp, path, true);
		}
	}
}
