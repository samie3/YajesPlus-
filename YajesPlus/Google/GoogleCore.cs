using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace YajesPlus.Google;

/// <summary>PKCE (RFC 7636) and state values for the loopback sign-in.</summary>
public static class GooglePkce
{
	public static string RandomUrlSafe(int bytes)
	{
		byte[] buffer = new byte[bytes];
		using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
		{
			rng.GetBytes(buffer);
		}
		return Base64Url(buffer);
	}

	/// <summary>43-128 characters from the unreserved set; 32 random bytes give 43.</summary>
	public static string NewVerifier()
	{
		return RandomUrlSafe(32);
	}

	public static string Challenge(string verifier)
	{
		using (SHA256 sha = SHA256.Create())
		{
			return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
		}
	}

	public static string Base64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
	}

	/// <summary>Constant-time comparison for the state value.</summary>
	public static bool SameState(string expected, string actual)
	{
		if (expected == null || actual == null || expected.Length != actual.Length)
		{
			return false;
		}
		int diff = 0;
		for (int i = 0; i < expected.Length; i++)
		{
			diff |= expected[i] ^ actual[i];
		}
		return diff == 0;
	}
}

/// <summary>Phone normalisation and de-duplication used when saving to Google Contacts.</summary>
public static class GooglePhones
{
	/// <summary>Digits only; a leading 00 international prefix is dropped.</summary>
	public static string Digits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			if (c >= '0' && c <= '9')
			{
				builder.Append(c);
			}
			else if (c >= '\u0660' && c <= '\u0669')
			{
				builder.Append((char)('0' + (c - '\u0660')));
			}
			else if (c >= '\u06F0' && c <= '\u06F9')
			{
				builder.Append((char)('0' + (c - '\u06F0')));
			}
		}
		string digits = builder.ToString();
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return digits;
	}

	/// <summary>Matching key: the last 9 digits, so 0501234567, 966501234567 and +966 50 123 4567 are one number.
	/// Numbers shorter than 7 digits are not real phone numbers and get no key.</summary>
	public static string Key(string value)
	{
		string digits = Digits(value);
		if (digits.Length < 7)
		{
			return "";
		}
		return digits.Length > 9 ? digits.Substring(digits.Length - 9) : digits.TrimStart('0');
	}

	/// <summary>The number as it should be written to Google: international form with + when it looks international.</summary>
	public static string ForGoogle(string value)
	{
		string digits = Digits(value);
		if (digits.Length == 0)
		{
			return "";
		}
		if (digits.StartsWith("0", StringComparison.Ordinal) || digits.Length < 10)
		{
			return digits;
		}
		return "+" + digits;
	}
}

public sealed class GoogleContactInput
{
	public string Name { get; set; } = "";

	public string Phone { get; set; } = "";

	public string Organization { get; set; } = "";

	public string Email { get; set; } = "";

	public string Note { get; set; } = "";
}

public sealed class GoogleDedupeResult
{
	public List<GoogleContactInput> ToCreate { get; } = new List<GoogleContactInput>();

	public int AlreadyInGoogle { get; set; }

	public int DuplicatesInList { get; set; }

	public int NoNumber { get; set; }
}

public static class GoogleDedupe
{
	/// <summary>Drops rows without a usable number, rows repeated in the list, and rows already in Google.</summary>
	public static GoogleDedupeResult Plan(IEnumerable<GoogleContactInput> rows, IEnumerable<string> existingGooglePhones)
	{
		HashSet<string> inGoogle = new HashSet<string>(StringComparer.Ordinal);
		foreach (string phone in existingGooglePhones ?? Enumerable.Empty<string>())
		{
			string key = GooglePhones.Key(phone);
			if (key.Length > 0)
			{
				inGoogle.Add(key);
			}
		}
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		GoogleDedupeResult result = new GoogleDedupeResult();
		foreach (GoogleContactInput row in rows ?? Enumerable.Empty<GoogleContactInput>())
		{
			if (row == null)
			{
				continue;
			}
			string key = GooglePhones.Key(row.Phone);
			if (key.Length == 0)
			{
				result.NoNumber++;
				continue;
			}
			if (!seen.Add(key))
			{
				result.DuplicatesInList++;
				continue;
			}
			if (inGoogle.Contains(key))
			{
				result.AlreadyInGoogle++;
				continue;
			}
			result.ToCreate.Add(row);
		}
		return result;
	}
}

public static class GoogleChunks
{
	public static List<List<T>> Split<T>(IList<T> items, int size)
	{
		if (size < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(size));
		}
		List<List<T>> chunks = new List<List<T>>();
		if (items == null)
		{
			return chunks;
		}
		for (int start = 0; start < items.Count; start += size)
		{
			chunks.Add(items.Skip(start).Take(Math.Min(size, items.Count - start)).ToList());
		}
		return chunks;
	}
}
