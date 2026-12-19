using System;
using System.Text;

namespace YajesPlus.Contacts;

/// <summary>
/// Turns one written phone number into its international digits (no plus), for example
/// "+966 (0)50 123 4567", "0501234567", "٠٥٠١٢٣٤٥٦٧", "501234567" and "00966501234567" all become "966501234567".
/// Pure and settings-free so it can be unit tested; callers pass the user's country code and auto-prefix setting.
/// </summary>
public static class PhoneNormalizer
{
	public const string DefaultCountryCode = "966";

	private struct LengthRule
	{
		public string Prefix;
		public int Min;
		public int Max;

		public LengthRule(string prefix, int min, int max)
		{
			Prefix = prefix;
			Min = min;
			Max = max;
		}
	}

	// Total digit counts (country code included) for the countries Yajes Plus users message most.
	// Everything else is checked against the E.164 range.
	private static readonly LengthRule[] Rules =
	{
		new LengthRule("966", 12, 12),
		new LengthRule("971", 11, 12),
		new LengthRule("965", 11, 11),
		new LengthRule("973", 11, 11),
		new LengthRule("974", 11, 11),
		new LengthRule("968", 11, 11),
		new LengthRule("962", 11, 12),
		new LengthRule("964", 12, 13),
		new LengthRule("963", 11, 12),
		new LengthRule("967", 11, 12),
		new LengthRule("970", 11, 12),
		new LengthRule("961", 10, 11),
		new LengthRule("249", 12, 12),
		new LengthRule("212", 12, 12),
		new LengthRule("213", 12, 12),
		new LengthRule("216", 11, 11),
		new LengthRule("218", 12, 12),
		new LengthRule("20", 11, 12),
		new LengthRule("90", 12, 12),
		new LengthRule("92", 11, 12),
		new LengthRule("91", 12, 12),
		new LengthRule("44", 11, 13),
		new LengthRule("1", 11, 11)
	};

	public const int MinDigits = 8;

	public const int MaxDigits = 15;

	/// <summary>ASCII digits for any Unicode decimal digit (Arabic-Indic, Extended Arabic-Indic, full width, ...).</summary>
	public static char AsciiDigit(char value)
	{
		if (value >= '0' && value <= '9')
		{
			return value;
		}
		if (char.IsDigit(value))
		{
			double numeric = char.GetNumericValue(value);
			if (numeric >= 0 && numeric <= 9)
			{
				return (char)('0' + (int)numeric);
			}
		}
		return '\0';
	}

	/// <summary>Only the ASCII digits of a value, converting other digit scripts.</summary>
	public static string Digits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char character in value)
		{
			char digit = AsciiDigit(character);
			if (digit != '\0')
			{
				builder.Append(digit);
			}
		}
		return builder.ToString();
	}

	/// <summary>True when the written value starts with a plus sign (ignoring spaces and direction marks).</summary>
	public static bool StartsWithPlus(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		foreach (char character in value)
		{
			if (character == '+' || character == '\uFF0B')
			{
				return true;
			}
			if (char.IsWhiteSpace(character) || IsFormatMark(character))
			{
				continue;
			}
			return false;
		}
		return false;
	}

	public static bool IsFormatMark(char value)
	{
		return value == '\u200E' || value == '\u200F' || value == '\u061C' || value == '\u200B' || value == '\u200C' || value == '\u200D' || value == '\uFEFF'
			|| (value >= '\u202A' && value <= '\u202E') || (value >= '\u2066' && value <= '\u2069');
	}

	/// <summary>International digits for a written number, or "" when it is not a usable phone number.</summary>
	public static string Normalize(string value, string countryCode = DefaultCountryCode, bool autoPrefix = true)
	{
		return Normalize(Digits(value), StartsWithPlus(value), countryCode, autoPrefix);
	}

	/// <summary>International digits for ASCII digits that were written with or without a leading plus.</summary>
	public static string Normalize(string digits, bool plus, string countryCode, bool autoPrefix)
	{
		if (string.IsNullOrEmpty(digits))
		{
			return "";
		}
		string country = CleanCountryCode(countryCode);
		bool international = plus;
		if (!plus && digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
			international = true;
		}
		if (international)
		{
			digits = DropTrunkZero(digits);
			return IsValid(digits, true) ? digits : "";
		}
		if (autoPrefix)
		{
			if (country == "966" && (digits.StartsWith("800", StringComparison.Ordinal) || digits.StartsWith("92", StringComparison.Ordinal)) && digits.Length <= 10)
			{
				// Saudi toll-free (800) and unified (92xx) numbers cannot have WhatsApp.
				return "";
			}
			if (digits.Length >= 9 && digits.Length <= 12 && digits[0] == '0')
			{
				string local = country + digits.Substring(1);
				return IsValid(local, true) ? local : "";
			}
			if (digits.Length == 9 && digits[0] == '5')
			{
				string mobile = country + digits;
				return IsValid(mobile, true) ? mobile : "";
			}
			if (country.Length > 0 && digits.StartsWith(country, StringComparison.Ordinal))
			{
				string trimmed = DropTrunkZero(digits);
				if (IsValid(trimmed, true))
				{
					return trimmed;
				}
			}
		}
		// Written without a plus or a local prefix: only a full international number counts.
		return digits.Length >= 10 && IsValid(digits, true) ? digits : (!autoPrefix && digits.Length >= MinDigits && digits.Length <= MaxDigits ? digits : "");
	}

	/// <summary>"+966 0 50..." and "9660501234567" carry a domestic trunk zero after the country code; drop it.</summary>
	private static string DropTrunkZero(string digits)
	{
		LengthRule rule;
		if (TryRule(digits, out rule) && digits.Length > rule.Prefix.Length && digits[rule.Prefix.Length] == '0'
			&& digits.Length - 1 >= rule.Min && digits.Length - 1 <= rule.Max)
		{
			return rule.Prefix + digits.Substring(rule.Prefix.Length + 1);
		}
		return digits;
	}

	private static bool TryRule(string digits, out LengthRule found)
	{
		foreach (LengthRule rule in Rules)
		{
			if (digits.StartsWith(rule.Prefix, StringComparison.Ordinal))
			{
				found = rule;
				return true;
			}
		}
		found = default(LengthRule);
		return false;
	}

	/// <summary>True when the digits have the length the country uses (fixed for the countries in the table).</summary>
	public static bool HasFixedLength(string digits)
	{
		LengthRule rule;
		return TryRule(digits, out rule) && rule.Min == rule.Max;
	}

	private static bool IsValid(string digits, bool international)
	{
		if (!international || digits.Length < MinDigits || digits.Length > MaxDigits)
		{
			return false;
		}
		LengthRule rule;
		if (TryRule(digits, out rule))
		{
			if (digits.Length < rule.Min || digits.Length > rule.Max)
			{
				return false;
			}
			if (rule.Prefix == "966")
			{
				// 800 (toll free) and 92x (unified) are not personal lines, and 9660 is a trunk-zero typo.
				char first = digits[3];
				return first != '0' && first != '8' && first != '9';
			}
		}
		return true;
	}

	private static string CleanCountryCode(string value)
	{
		string digits = Digits(value);
		return digits.Length >= 1 && digits.Length <= 4 ? digits : DefaultCountryCode;
	}
}
