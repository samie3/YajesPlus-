using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace YajesPlus;

/// <summary>
/// Small pure rules from the 22 Dec 2026 audit (docs/AUDIT-2026-12-22.md). No UI, files or network here, so
/// tools/tests/audit-rules links this file and tests every rule on its own.
/// </summary>
internal static class AuditRules
{
	// ---------------------------------------------------------------- script literals for the vendor helper

	/// <summary>Text placed between backticks in a script the vendor WPPHelper builds (messages, captions, titles).</summary>
	public static string JsTemplate(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		StringBuilder builder = new StringBuilder(value.Length + 8);
		for (int index = 0; index < value.Length; index++)
		{
			char character = value[index];
			switch (character)
			{
			case '\\':
				builder.Append("\\\\");
				break;
			case '`':
				builder.Append("\\`");
				break;
			case '$':
				builder.Append(index + 1 < value.Length && value[index + 1] == '{' ? "\\$" : "$");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\u2028':
				builder.Append("\\u2028");
				break;
			case '\u2029':
				builder.Append("\\u2029");
				break;
			default:
				builder.Append(character);
				break;
			}
		}
		return builder.ToString();
	}

	/// <summary>Text placed between single quotes in a script the vendor WPPHelper builds (numbers, ids, button and poll choices).</summary>
	public static string JsSingleQuote(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		StringBuilder builder = new StringBuilder(value.Length + 8);
		foreach (char character in value)
		{
			switch (character)
			{
			case '\\':
				builder.Append("\\\\");
				break;
			case '\'':
				builder.Append("\\'");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\n':
				builder.Append("\\n");
				break;
			case '\u2028':
				builder.Append("\\u2028");
				break;
			case '\u2029':
				builder.Append("\\u2029");
				break;
			default:
				builder.Append(character);
				break;
			}
		}
		return builder.ToString();
	}

	/// <summary>Text the vendor helper puts between backticks in one script and between single quotes in another (file
	/// names: `filename: `...`` for videos and documents, `filename: '...'` for images). Escaped for both, so it stays
	/// text either way: backslash, both quotes, backtick, "${", line breaks.</summary>
	public static string JsAnyQuote(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		StringBuilder builder = new StringBuilder(value.Length + 8);
		for (int index = 0; index < value.Length; index++)
		{
			char character = value[index];
			switch (character)
			{
			case '\\':
				builder.Append("\\\\");
				break;
			case '\'':
				builder.Append("\\'");
				break;
			case '`':
				builder.Append("\\`");
				break;
			case '$':
				builder.Append(index + 1 < value.Length && value[index + 1] == '{' ? "\\$" : "$");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\n':
				builder.Append("\\n");
				break;
			case '\u2028':
				builder.Append("\\u2028");
				break;
			case '\u2029':
				builder.Append("\\u2029");
				break;
			default:
				builder.Append(character);
				break;
			}
		}
		return builder.ToString();
	}

	/// <summary>A coordinate the vendor helper puts in a script as a bare number: a number, or null when it is not one.</summary>
	public static string JsNumber(string value)
	{
		string text = (value ?? "").Trim();
		if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double number)
			&& !double.IsNaN(number) && !double.IsInfinity(number))
		{
			return number.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
		}
		return "null";
	}

	// ---------------------------------------------------------------- update.json and downloads

	public static bool IsSha256Hex(string value)
	{
		if (value == null || value.Length != 64)
		{
			return false;
		}
		foreach (char c in value)
		{
			if (!Uri.IsHexDigit(c))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>https, or http to this PC only (a local test feed).</summary>
	public static bool IsAllowedDownloadUri(string url, out Uri uri)
	{
		uri = null;
		if (!Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out Uri parsed))
		{
			return false;
		}
		if (parsed.Scheme == Uri.UriSchemeHttps || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback))
		{
			uri = parsed;
			return true;
		}
		return false;
	}

	/// <summary>
	/// The installer to run is the one update.json names. A url or checksum the page sends along must be the same,
	/// so a page script can never choose what gets installed.
	/// </summary>
	public static bool PageMatchesManifest(string pageUrl, string pageSha256, string manifestUrl, string manifestSha256)
	{
		string url = (pageUrl ?? "").Trim();
		string sha = (pageSha256 ?? "").Trim();
		if (url.Length > 0 && !string.Equals(url, (manifestUrl ?? "").Trim(), StringComparison.Ordinal))
		{
			return false;
		}
		if (sha.Length > 0 && !string.Equals(sha, (manifestSha256 ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	/// <summary>File name of the downloaded installer: never a path taken from outside.</summary>
	public static string UpdateFileName(string version)
	{
		if (Version.TryParse((version ?? "").Trim(), out Version parsed) && parsed.Major >= 0)
		{
			return "YajesPlus-" + parsed.ToString(Math.Max(2, Math.Min(3, CountParts(parsed)))) + ".msi";
		}
		return "YajesPlus-update.msi";
	}

	private static int CountParts(Version version)
	{
		return version.Build < 0 ? 2 : 3;
	}

	/// <summary>Chrome for Testing downloads come only from Google's own storage over https.</summary>
	public static bool IsTrustedDriverUrl(string url)
	{
		if (!Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return false;
		}
		string host = uri.Host.ToLowerInvariant();
		string path = uri.AbsolutePath;
		bool chromeForTesting = (host == "storage.googleapis.com" && path.StartsWith("/chrome-for-testing-public/", StringComparison.Ordinal))
			|| (host == "edgedl.me.gvt1.com" && path.StartsWith("/edgedl/chrome/chrome-for-testing/", StringComparison.Ordinal));
		return chromeForTesting && path.EndsWith("/chromedriver-win32.zip", StringComparison.Ordinal);
	}

	/// <summary>
	/// Checks a body against Google Cloud Storage's x-goog-hash header ("crc32c=...,md5=..."). Returns null when the
	/// header names no md5 (nothing to compare), true or false otherwise.
	/// </summary>
	public static bool? GoogHashMatches(string header, byte[] md5OfBody)
	{
		if (string.IsNullOrWhiteSpace(header) || md5OfBody == null)
		{
			return null;
		}
		foreach (string part in header.Split(','))
		{
			string item = part.Trim();
			if (!item.StartsWith("md5=", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string expected = item.Substring(4).Trim();
			return string.Equals(expected, Convert.ToBase64String(md5OfBody), StringComparison.Ordinal);
		}
		return null;
	}

	// ---------------------------------------------------------------- TLS

	private const int Ssl3 = 48;
	private const int Tls10 = 192;
	private const int Tls11 = 768;
	private const int Tls12 = 3072;

	/// <summary>
	/// Process-wide TLS setting without SSL 3, TLS 1.0 and 1.1. The Windows default (0) stays: Windows then picks
	/// the versions, TLS 1.3 included.
	/// </summary>
	public static SecurityProtocolType HardenTls(SecurityProtocolType current)
	{
		int value = (int)current;
		if (value == 0)
		{
			return current;
		}
		value = (value | Tls12) & ~(Ssl3 | Tls10 | Tls11);
		return (SecurityProtocolType)value;
	}

	// ---------------------------------------------------------------- AI server address

	/// <summary>
	/// An address typed without http:// or https:// gets https://, unless it is on this PC or the local network
	/// (Ollama, LM Studio, llama.cpp), where http:// stays the default.
	/// </summary>
	public static string AiBaseUrlWithScheme(string url)
	{
		string value = (url ?? "").Trim().TrimEnd('/');
		if (value.Length == 0 || value.IndexOf("://", StringComparison.Ordinal) >= 0)
		{
			return value;
		}
		string host = value;
		int slash = host.IndexOf('/');
		if (slash >= 0)
		{
			host = host.Substring(0, slash);
		}
		host = HostWithoutPort(host);
		return (IsLocalNetworkHost(host) ? "http://" : "https://") + value;
	}

	/// <summary>An API key may go over plain http only to this PC or the local network.</summary>
	public static bool AiBaseUrlAllowed(Uri uri)
	{
		if (uri == null)
		{
			return false;
		}
		if (uri.Scheme == Uri.UriSchemeHttps)
		{
			return true;
		}
		return uri.Scheme == Uri.UriSchemeHttp && IsLocalNetworkHost(uri.Host);
	}

	private static string HostWithoutPort(string host)
	{
		if (host.StartsWith("[", StringComparison.Ordinal))
		{
			int end = host.IndexOf(']');
			return end > 0 ? host.Substring(1, end - 1) : host;
		}
		int colon = host.IndexOf(':');
		if (colon >= 0 && host.IndexOf(':', colon + 1) < 0)
		{
			return host.Substring(0, colon);
		}
		return host;
	}

	public static bool IsLocalNetworkHost(string host)
	{
		string value = (host ?? "").Trim().Trim('[', ']').ToLowerInvariant();
		if (value.Length == 0)
		{
			return false;
		}
		if (value == "localhost" || value.EndsWith(".localhost", StringComparison.Ordinal))
		{
			return true;
		}
		if (IPAddress.TryParse(value, out IPAddress address))
		{
			if (IPAddress.IsLoopback(address))
			{
				return true;
			}
			if (address.AddressFamily == AddressFamily.InterNetwork)
			{
				byte[] b = address.GetAddressBytes();
				return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
			}
			if (address.AddressFamily == AddressFamily.InterNetworkV6)
			{
				byte[] b = address.GetAddressBytes();
				return address.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC;
			}
			return false;
		}
		if (value.IndexOf('.') < 0)
		{
			return true;
		}
		return value.EndsWith(".local", StringComparison.Ordinal) || value.EndsWith(".lan", StringComparison.Ordinal)
			|| value.EndsWith(".internal", StringComparison.Ordinal) || value.EndsWith(".home.arpa", StringComparison.Ordinal);
	}

	// ---------------------------------------------------------------- error log retention

	private static readonly System.Text.RegularExpressions.Regex ErrorLogName = new System.Text.RegularExpressions.Regex(
		"_[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\\.json$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

	/// <summary>
	/// Error logs (one "Source_guid.json" file per error) older than <paramref name="days"/> days, and the oldest beyond
	/// the newest <paramref name="keep"/>. Other files in the folder (maps-engine.log, send-diagnostics.log) are never chosen.
	/// </summary>
	public static List<string> ErrorLogsToDelete(IEnumerable<KeyValuePair<string, DateTime>> files, DateTime now, int keep = 2000, int days = 30)
	{
		List<KeyValuePair<string, DateTime>> logs = new List<KeyValuePair<string, DateTime>>();
		foreach (KeyValuePair<string, DateTime> file in files ?? new KeyValuePair<string, DateTime>[0])
		{
			if (!string.IsNullOrEmpty(file.Key) && ErrorLogName.IsMatch(file.Key))
			{
				logs.Add(file);
			}
		}
		logs.Sort((a, b) => b.Value.CompareTo(a.Value));
		List<string> delete = new List<string>();
		DateTime cutoff = now.AddDays(-Math.Max(1, days));
		for (int index = 0; index < logs.Count; index++)
		{
			if (index >= Math.Max(0, keep) || logs[index].Value < cutoff)
			{
				delete.Add(logs[index].Key);
			}
		}
		return delete;
	}

	// ---------------------------------------------------------------- incoming messages (AI Reply)

	private static readonly HashSet<string> VoiceTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ptt", "audio" };

	private static readonly HashSet<string> MediaTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"image", "video", "document", "sticker", "gif", "ptv", "location", "vcard", "multi_vcard", "ptt", "audio", "product", "order", "list", "buttons"
	};

	/// <summary>
	/// Only voice notes and audio are sent to speech-to-text. An unknown type (older message lists give none) keeps
	/// the earlier behaviour: try it.
	/// </summary>
	public static bool InboxMayBeVoice(string type)
	{
		string value = (type ?? "").Trim();
		return value.Length == 0 || VoiceTypes.Contains(value);
	}

	/// <summary>
	/// The text AI Reply reads for an incoming message: the caption for pictures, files and other media (WhatsApp Web
	/// keeps a small base64 preview picture in their body), the body for text.
	/// </summary>
	public static string InboxMessageText(string type, string body, string caption)
	{
		string kind = (type ?? "").Trim();
		if (kind.Length > 0 && MediaTypes.Contains(kind))
		{
			return (caption ?? "").Trim();
		}
		string text = body ?? "";
		return LooksLikeBase64Preview(text) ? (caption ?? "").Trim() : text;
	}

	/// <summary>A base64 picture (JPEG, PNG or WebP preview) rather than words.</summary>
	public static bool LooksLikeBase64Preview(string value)
	{
		string text = (value ?? "").Trim();
		if (text.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (text.Length < 100)
		{
			return false;
		}
		if (!(text.StartsWith("/9j/", StringComparison.Ordinal) || text.StartsWith("iVBORw0KGgo", StringComparison.Ordinal) || text.StartsWith("UklGR", StringComparison.Ordinal)))
		{
			return false;
		}
		foreach (char c in text)
		{
			bool base64 = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '+' || c == '/' || c == '=';
			if (!base64)
			{
				return false;
			}
		}
		return true;
	}
}
