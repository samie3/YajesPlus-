using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Yajes Plus 1.1.0 (feat/maps): pure rules for Google Maps leads - phone normalisation, duplicate grouping and field
// merging, website social/email extraction, email syntax, city grid tiles and export filters. No Windows, database
// or network dependencies, so tools/mapsplus-tests runs the same code on the CI runner.
namespace YajesPlus.MapsPlus;

/// <summary>Turns phone numbers as Google Maps shows them into E.164 (+9665xxxxxxxx).</summary>
internal static class MapsPhone
{
	/// <summary>Returns "+digits" or "" when the value is not a usable phone number.</summary>
	public static string ToE164(string value, string defaultCountryCode)
	{
		string country = Digits(defaultCountryCode ?? "");
		if (country.Length == 0 || country.Length > 4)
		{
			country = "966";
		}
		string text = AsciiDigits(value ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		// Stop at an extension ("ext 12", "x12", "تحويلة").
		Match extension = Regex.Match(text, @"(?i)(ext\.?|extension|x|تحويلة)\s*\d+\s*$");
		if (extension.Success && extension.Index > 0)
		{
			text = text.Substring(0, extension.Index);
		}
		bool plus = text.TrimStart().StartsWith("+", StringComparison.Ordinal);
		string digits = Digits(text);
		if (digits.Length == 0)
		{
			return "";
		}
		string international;
		if (plus)
		{
			international = digits;
		}
		else if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			international = digits.Substring(2);
		}
		else if (digits.StartsWith(country, StringComparison.Ordinal) && digits.Length > country.Length + 6 && !(country == "966" && digits.Length == 9))
		{
			international = digits;
		}
		else if (digits.StartsWith("0", StringComparison.Ordinal))
		{
			international = country + digits.TrimStart('0');
		}
		else if (country == "966" && digits.Length == 9 && (digits[0] == '5' || digits[0] == '9' || digits[0] == '8' || digits[0] == '1'))
		{
			international = country + digits;
		}
		else if (digits.Length >= 11)
		{
			international = digits;
		}
		else
		{
			international = country + digits;
		}
		// 966 0 5x...: a trunk zero kept after the country code.
		if (international.StartsWith(country + "0", StringComparison.Ordinal))
		{
			international = country + international.Substring(country.Length).TrimStart('0');
		}
		if (international.Length < 8 || international.Length > 15 || international[0] == '0')
		{
			return "";
		}
		if (international.StartsWith("966", StringComparison.Ordinal) && !IsPlausibleSaudi(international.Substring(3)))
		{
			return "";
		}
		return "+" + international;
	}

	/// <summary>Unified (9200...) and toll-free (800...) Saudi numbers are shared by every branch of a chain.</summary>
	public static bool IsSharedLine(string e164)
	{
		string value = e164 ?? "";
		return value.StartsWith("+966920", StringComparison.Ordinal)
			|| value.StartsWith("+966800", StringComparison.Ordinal)
			|| value.StartsWith("+9668001", StringComparison.Ordinal);
	}

	public static string AsciiDigits(string value)
	{
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char item in value)
		{
			if (item >= '\u0660' && item <= '\u0669')
			{
				builder.Append((char)('0' + (item - '\u0660')));
			}
			else if (item >= '\u06F0' && item <= '\u06F9')
			{
				builder.Append((char)('0' + (item - '\u06F0')));
			}
			else
			{
				builder.Append(item);
			}
		}
		return builder.ToString();
	}

	private static string Digits(string value)
	{
		return new string(AsciiDigits(value).Where(item => item >= '0' && item <= '9').ToArray());
	}

	private static bool IsPlausibleSaudi(string national)
	{
		// Mobile 5x xxx xxxx, landline 1x xxx xxxx (011..017), unified 9200 xxxxx: nine digits. Toll free 800: 10.
		if (national.Length == 9 && (national[0] == '5' || national[0] == '1' || national.StartsWith("92", StringComparison.Ordinal)))
		{
			return true;
		}
		return national.StartsWith("800", StringComparison.Ordinal) && national.Length >= 9 && national.Length <= 11;
	}
}

/// <summary>Stable identities of a Google Maps place, used to find the same place across runs, tiles and searches.</summary>
internal static class MapsPlaceIdentity
{
	private static readonly Regex FeatureId = new Regex(@"!1s(0x[0-9a-fA-F]+):(0x[0-9a-fA-F]+)", RegexOptions.Compiled);
	private static readonly Regex CidParam = new Regex(@"[?&]cid=(\d+)", RegexOptions.Compiled);
	private static readonly Regex PlaceIdParam = new Regex(@"(?:place_id:|query_place_id=|placeid=)([A-Za-z0-9_-]{10,})", RegexOptions.Compiled);

	/// <summary>The keys that, when shared by two rows, mean they are the same place.</summary>
	public static List<string> Keys(string placeId, string cid, string link, string phoneE164, bool byPhone)
	{
		List<string> keys = new List<string>();
		string pid = (placeId ?? "").Trim();
		if (pid.Length > 0)
		{
			keys.Add("pid:" + pid);
		}
		string cidValue = NormalizeCid(cid);
		if (cidValue.Length > 0)
		{
			keys.Add("cid:" + cidValue);
		}
		string url = (link ?? "").Trim();
		if (url.Length > 0)
		{
			Match feature = FeatureId.Match(url);
			if (feature.Success)
			{
				string fromFeature = HexToDecimal(feature.Groups[2].Value);
				if (fromFeature.Length > 0)
				{
					keys.Add("cid:" + fromFeature);
				}
			}
			Match cidParam = CidParam.Match(url);
			if (cidParam.Success)
			{
				keys.Add("cid:" + NormalizeCid(cidParam.Groups[1].Value));
			}
			Match placeParam = PlaceIdParam.Match(url);
			if (placeParam.Success)
			{
				keys.Add("pid:" + placeParam.Groups[1].Value);
			}
			if (!feature.Success && !cidParam.Success && !placeParam.Success)
			{
				keys.Add("url:" + CanonicalUrl(url));
			}
		}
		string phone = phoneE164 ?? "";
		if (byPhone && phone.Length > 0 && !MapsPhone.IsSharedLine(phone))
		{
			keys.Add("tel:" + phone);
		}
		return keys.Distinct(StringComparer.Ordinal).ToList();
	}

	public static string NormalizeCid(string value)
	{
		string text = (value ?? "").Trim();
		if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
		{
			return HexToDecimal(text);
		}
		ulong number;
		return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0
			? number.ToString(CultureInfo.InvariantCulture)
			: "";
	}

	private static string HexToDecimal(string hex)
	{
		string text = (hex ?? "").Trim();
		if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(2);
		}
		ulong number;
		return text.Length > 0 && text.Length <= 16 && ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number) && number > 0
			? number.ToString(CultureInfo.InvariantCulture)
			: "";
	}

	private static string CanonicalUrl(string url)
	{
		string text = url.Trim();
		int query = text.IndexOf('?');
		if (query >= 0)
		{
			text = text.Substring(0, query);
		}
		text = Regex.Replace(text, @"^https?://(www\.)?", "", RegexOptions.IgnoreCase);
		return text.TrimEnd('/').ToLowerInvariant();
	}
}

/// <summary>One stored place as the duplicate merger sees it.</summary>
internal sealed class MapsMergeRow
{
	public string Key = "";
	public string PlaceId = "";
	public string Cid = "";
	public string Link = "";
	public string Title = "";
	public string Category = "";
	public string Address = "";
	public string Phone = "";
	public string Website = "";
	public string Emails = "";
	public string Rating = "";
	public string ReviewCount = "";
	public string Latitude = "";
	public string Longitude = "";
	public string OpenHours = "";
	public string FirstSeen = "";
	public string LastSeen = "";
	public int SeenRuns;

	public int Richness()
	{
		return new[] { PlaceId, Cid, Link, Title, Category, Address, Phone, Website, Emails, Rating, ReviewCount, Latitude, Longitude, OpenHours }
			.Count(value => !string.IsNullOrWhiteSpace(value));
	}
}

internal sealed class MapsMergeGroup
{
	public MapsMergeRow Kept;
	public List<MapsMergeRow> Removed = new List<MapsMergeRow>();
}

/// <summary>Groups rows that are the same place and merges each group into its richest row.</summary>
internal static class MapsMerge
{
	public static List<MapsMergeGroup> FindGroups(IList<MapsMergeRow> rows, string defaultCountryCode, bool byPhone)
	{
		int[] parent = Enumerable.Range(0, rows.Count).ToArray();
		Func<int, int> find = null;
		find = index =>
		{
			while (parent[index] != index)
			{
				parent[index] = parent[parent[index]];
				index = parent[index];
			}
			return index;
		};
		Dictionary<string, int> owner = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int index = 0; index < rows.Count; index++)
		{
			MapsMergeRow row = rows[index];
			string phone = MapsPhone.ToE164(row.Phone, defaultCountryCode);
			foreach (string key in MapsPlaceIdentity.Keys(row.PlaceId, row.Cid, row.Link, phone, byPhone))
			{
				int other;
				if (owner.TryGetValue(key, out other))
				{
					int a = find(index);
					int b = find(other);
					if (a != b)
					{
						parent[a] = b;
					}
				}
				else
				{
					owner[key] = index;
				}
			}
		}
		Dictionary<int, List<MapsMergeRow>> groups = new Dictionary<int, List<MapsMergeRow>>();
		for (int index = 0; index < rows.Count; index++)
		{
			int root = find(index);
			List<MapsMergeRow> members;
			if (!groups.TryGetValue(root, out members))
			{
				members = new List<MapsMergeRow>();
				groups[root] = members;
			}
			members.Add(rows[index]);
		}
		List<MapsMergeGroup> result = new List<MapsMergeGroup>();
		foreach (List<MapsMergeRow> members in groups.Values.Where(list => list.Count > 1))
		{
			MapsMergeRow keeper = members
				.OrderByDescending(row => row.Key.StartsWith("pid:", StringComparison.Ordinal))
				.ThenByDescending(row => row.Richness())
				.ThenBy(row => row.FirstSeen, StringComparer.Ordinal)
				.ThenBy(row => row.Key, StringComparer.Ordinal)
				.First();
			result.Add(new MapsMergeGroup { Kept = keeper, Removed = members.Where(row => !ReferenceEquals(row, keeper)).ToList() });
		}
		return result;
	}

	/// <summary>
	/// Merges a group into one row: each field keeps a value when any row has one (the most recently seen row wins a
	/// conflict), emails are combined, the review count is the highest and the rating comes from that row.
	/// </summary>
	public static MapsMergeRow Merge(MapsMergeGroup group)
	{
		List<MapsMergeRow> all = new List<MapsMergeRow> { group.Kept };
		all.AddRange(group.Removed);
		List<MapsMergeRow> newestFirst = all.OrderByDescending(row => row.LastSeen, StringComparer.Ordinal).ToList();
		Func<Func<MapsMergeRow, string>, string, string> pick = (field, preferred) =>
		{
			if (!string.IsNullOrWhiteSpace(preferred))
			{
				return preferred;
			}
			MapsMergeRow source = newestFirst.FirstOrDefault(row => !string.IsNullOrWhiteSpace(field(row)));
			return source == null ? "" : field(source);
		};
		MapsMergeRow best = newestFirst.OrderByDescending(row => ParseInt(row.ReviewCount)).First();
		MapsMergeRow merged = new MapsMergeRow
		{
			Key = group.Kept.Key,
			PlaceId = pick(row => row.PlaceId, group.Kept.PlaceId),
			Cid = pick(row => row.Cid, group.Kept.Cid),
			Link = pick(row => row.Link, group.Kept.Link),
			Title = pick(row => row.Title, null),
			Category = pick(row => row.Category, null),
			Address = pick(row => row.Address, null),
			Phone = pick(row => row.Phone, null),
			Website = pick(row => row.Website, null),
			Emails = JoinEmails(all.Select(row => row.Emails)),
			ReviewCount = ParseInt(best.ReviewCount) > 0 ? best.ReviewCount : pick(row => row.ReviewCount, null),
			Rating = !string.IsNullOrWhiteSpace(best.Rating) ? best.Rating : pick(row => row.Rating, null),
			Latitude = pick(row => row.Latitude, null),
			Longitude = pick(row => row.Longitude, null),
			OpenHours = pick(row => row.OpenHours, null),
			FirstSeen = all.Select(row => row.FirstSeen).Where(value => !string.IsNullOrEmpty(value)).OrderBy(value => value, StringComparer.Ordinal).FirstOrDefault() ?? "",
			LastSeen = all.Select(row => row.LastSeen).Where(value => !string.IsNullOrEmpty(value)).OrderByDescending(value => value, StringComparer.Ordinal).FirstOrDefault() ?? "",
			SeenRuns = all.Sum(row => row.SeenRuns)
		};
		// Lat/lng travel together.
		MapsMergeRow located = newestFirst.FirstOrDefault(row => !string.IsNullOrWhiteSpace(row.Latitude) && !string.IsNullOrWhiteSpace(row.Longitude));
		if (located != null)
		{
			merged.Latitude = located.Latitude;
			merged.Longitude = located.Longitude;
		}
		return merged;
	}

	public static string JoinEmails(IEnumerable<string> values)
	{
		List<string> result = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string value in values ?? Enumerable.Empty<string>())
		{
			foreach (string part in (value ?? "").Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
			{
				string email = part.Trim().Trim('<', '>', '"', '\'').ToLowerInvariant();
				if (email.Length > 0 && seen.Add(email))
				{
					result.Add(email);
				}
			}
		}
		return string.Join(", ", result);
	}

	public static int ParseInt(string value)
	{
		string digits = new string(MapsPhone.AsciiDigits(value ?? "").Where(char.IsDigit).ToArray());
		int number;
		return digits.Length > 0 && digits.Length < 10 && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out number) ? number : 0;
	}

	public static double ParseDouble(string value)
	{
		string text = MapsPhone.AsciiDigits(value ?? "").Trim().Replace('\u066B', '.').Replace(',', '.');
		double number;
		return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? number : 0;
	}
}

/// <summary>Email syntax check (the MX lookup lives in MapsEmailCheck).</summary>
internal static class MapsEmailSyntax
{
	private static readonly Regex Pattern = new Regex(
		@"^[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*@([A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,24}$",
		RegexOptions.Compiled);

	private static readonly string[] AssetSuffixes = { ".png", ".jpg", ".jpeg", ".gif", ".svg", ".webp", ".css", ".js" };

	public static bool IsValid(string email)
	{
		string value = (email ?? "").Trim();
		if (value.Length < 6 || value.Length > 254)
		{
			return false;
		}
		int at = value.IndexOf('@');
		if (at < 1 || at > 64 || at != value.LastIndexOf('@'))
		{
			return false;
		}
		string lower = value.ToLowerInvariant();
		if (AssetSuffixes.Any(suffix => lower.EndsWith(suffix, StringComparison.Ordinal)))
		{
			return false;
		}
		return Pattern.IsMatch(value);
	}

	public static string Domain(string email)
	{
		string value = (email ?? "").Trim();
		int at = value.LastIndexOf('@');
		return at < 0 ? "" : value.Substring(at + 1).ToLowerInvariant();
	}
}

/// <summary>Social profiles and emails found in a business website's HTML.</summary>
internal sealed class MapsSiteFindings
{
	public Dictionary<string, string> Socials = new Dictionary<string, string>(StringComparer.Ordinal);
	public List<string> Emails = new List<string>();
	public string ContactPage = "";
}

internal static class MapsSiteParser
{
	public static readonly string[] Networks = { "instagram", "facebook", "x", "linkedin", "tiktok", "snapchat" };

	private static readonly Regex Href = new Regex(@"href\s*=\s*[""']([^""'#]+)[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
	private static readonly Regex BareSocial = new Regex(@"https?://(?:www\.|m\.|[a-z]{2}\.)?(?:instagram\.com|facebook\.com|fb\.com|twitter\.com|x\.com|linkedin\.com|tiktok\.com|snapchat\.com)/[^\s""'<>\\)]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
	private static readonly Regex EmailText = new Regex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,24}", RegexOptions.Compiled);
	private static readonly Regex ContactWord = new Regex(@"(?i)(contact|about|اتصل|تواصل|من-نحن|about-us)", RegexOptions.Compiled);

	public static MapsSiteFindings Parse(string html, string pageUrl)
	{
		MapsSiteFindings findings = new MapsSiteFindings();
		string text = html ?? "";
		List<string> links = Href.Matches(text).Cast<Match>().Select(match => System.Net.WebUtility.HtmlDecode(match.Groups[1].Value.Trim())).ToList();
		links.AddRange(BareSocial.Matches(text).Cast<Match>().Select(match => match.Value));
		foreach (string link in links)
		{
			if (link.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
			{
				string address = Uri.UnescapeDataString(link.Substring(7)).Split('?')[0].Trim();
				AddEmail(findings, address);
				continue;
			}
			string network;
			string profile = SocialProfile(link, out network);
			if (profile.Length > 0 && !findings.Socials.ContainsKey(network))
			{
				findings.Socials[network] = profile;
			}
		}
		string visible = Regex.Replace(text, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
		visible = System.Net.WebUtility.HtmlDecode(visible).Replace("[at]", "@").Replace("(at)", "@");
		foreach (Match match in EmailText.Matches(visible))
		{
			AddEmail(findings, match.Value);
		}
		Uri baseUri;
		if (Uri.TryCreate(pageUrl ?? "", UriKind.Absolute, out baseUri))
		{
			foreach (string link in links)
			{
				Uri target;
				if (!link.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) && ContactWord.IsMatch(link)
					&& Uri.TryCreate(baseUri, link, out target)
					&& (target.Scheme == Uri.UriSchemeHttp || target.Scheme == Uri.UriSchemeHttps)
					&& SameSite(baseUri.Host, target.Host)
					&& target.AbsolutePath.TrimEnd('/') != baseUri.AbsolutePath.TrimEnd('/'))
				{
					findings.ContactPage = target.GetLeftPart(UriPartial.Path);
					break;
				}
			}
		}
		return findings;
	}

	/// <summary>Returns a clean profile URL for a social link, or "" for share buttons, posts and non-social links.</summary>
	public static string SocialProfile(string link, out string network)
	{
		network = "";
		Uri uri;
		string text = (link ?? "").Trim();
		if (text.StartsWith("//", StringComparison.Ordinal))
		{
			text = "https:" + text;
		}
		if (!Uri.TryCreate(text, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			return "";
		}
		string host = uri.Host.ToLowerInvariant();
		host = Regex.Replace(host, @"^(www|m|mobile|web|[a-z]{2}(-[a-z]{2})?)\.", "");
		string[] segments = uri.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
		if (segments.Length == 0)
		{
			return "";
		}
		string first = segments[0].ToLowerInvariant();
		string[] blocked = { "share", "sharer", "sharer.php", "intent", "plugins", "dialog", "login", "signup", "home", "hashtag", "search", "explore", "p", "reel", "reels", "tv", "stories", "status", "watch", "events", "groups", "privacy", "legal", "help", "about", "policies", "tr", "embed", "oauth", "shareArticle", "sharearticle", "video", "photo.php", "story.php", "permalink.php", "i", "tag" };
		switch (host)
		{
			case "instagram.com":
				network = "instagram";
				return blocked.Contains(first) ? "" : "https://www.instagram.com/" + segments[0].TrimStart('@') + "/";
			case "facebook.com":
			case "fb.com":
				network = "facebook";
				if (first == "profile.php")
				{
					string id = QueryValue(uri.Query, "id");
					return id.Length > 0 ? "https://www.facebook.com/profile.php?id=" + id : "";
				}
				if (first == "pages" && segments.Length >= 2)
				{
					return "https://www.facebook.com/" + string.Join("/", segments.Take(Math.Min(3, segments.Length)));
				}
				return blocked.Contains(first) ? "" : "https://www.facebook.com/" + segments[0];
			case "twitter.com":
			case "x.com":
				network = "x";
				return blocked.Contains(first) || segments.Length > 1 && segments[1].ToLowerInvariant() == "status" ? "" : "https://x.com/" + segments[0].TrimStart('@');
			case "linkedin.com":
				network = "linkedin";
				if ((first == "company" || first == "in" || first == "school" || first == "showcase") && segments.Length >= 2)
				{
					return "https://www.linkedin.com/" + first + "/" + segments[1];
				}
				return "";
			case "tiktok.com":
				network = "tiktok";
				return first.StartsWith("@", StringComparison.Ordinal) && first.Length > 1 ? "https://www.tiktok.com/" + segments[0] : "";
			case "snapchat.com":
				network = "snapchat";
				if (first == "add" && segments.Length >= 2)
				{
					return "https://www.snapchat.com/add/" + segments[1];
				}
				return "";
			default:
				return "";
		}
	}

	private static string QueryValue(string query, string name)
	{
		foreach (string part in (query ?? "").TrimStart('?').Split('&'))
		{
			int equals = part.IndexOf('=');
			if (equals > 0 && string.Equals(part.Substring(0, equals), name, StringComparison.OrdinalIgnoreCase))
			{
				string value = part.Substring(equals + 1);
				return Regex.IsMatch(value, @"^\d+$") ? value : "";
			}
		}
		return "";
	}

	private static bool SameSite(string a, string b)
	{
		Func<string, string> bare = host => Regex.Replace((host ?? "").ToLowerInvariant(), @"^www\.", "");
		return bare(a) == bare(b);
	}

	private static void AddEmail(MapsSiteFindings findings, string value)
	{
		string email = (value ?? "").Trim().Trim('.', ',', ';', ':').ToLowerInvariant();
		if (MapsEmailSyntax.IsValid(email) && !findings.Emails.Contains(email) && !email.EndsWith("@example.com", StringComparison.Ordinal)
			&& !email.Contains("sentry") && !email.EndsWith("@wixpress.com", StringComparison.Ordinal) && !email.StartsWith("your", StringComparison.Ordinal))
		{
			findings.Emails.Add(email);
		}
	}
}

/// <summary>A point the query runs from, with the map zoom used for it.</summary>
internal sealed class MapsGridTile
{
	public int Index;
	public double Latitude;
	public double Longitude;

	public string Geo
	{
		get { return Latitude.ToString("0.######", CultureInfo.InvariantCulture) + "," + Longitude.ToString("0.######", CultureInfo.InvariantCulture); }
	}
}

internal sealed class MapsCityPreset
{
	public string Id = "";
	public string NameEn = "";
	public string NameAr = "";
	public double Latitude;
	public double Longitude;
	public double RadiusKm;
	public double TileKm;
}

internal static class MapsGrid
{
	public const double MinRadiusKm = 0.5;
	public const double MaxRadiusKm = 60;
	public const double MinTileKm = 0.5;
	public const double MaxTileKm = 10;
	public const int MaxTiles = 600;

	/// <summary>City centres with a radius covering the main built-up area (approximate; adjust per job).</summary>
	public static readonly MapsCityPreset[] Cities =
	{
		new MapsCityPreset { Id = "riyadh", NameEn = "Riyadh", NameAr = "الرياض", Latitude = 24.7136, Longitude = 46.6753, RadiusKm = 25, TileKm = 4 },
		new MapsCityPreset { Id = "jeddah", NameEn = "Jeddah", NameAr = "جدة", Latitude = 21.5433, Longitude = 39.1728, RadiusKm = 20, TileKm = 3 },
		new MapsCityPreset { Id = "makkah", NameEn = "Makkah", NameAr = "مكة المكرمة", Latitude = 21.3891, Longitude = 39.8579, RadiusKm = 12, TileKm = 2.5 },
		new MapsCityPreset { Id = "madinah", NameEn = "Madinah", NameAr = "المدينة المنورة", Latitude = 24.4686, Longitude = 39.6142, RadiusKm = 12, TileKm = 2.5 },
		new MapsCityPreset { Id = "dammam", NameEn = "Dammam", NameAr = "الدمام", Latitude = 26.4207, Longitude = 50.0888, RadiusKm = 15, TileKm = 3 },
		new MapsCityPreset { Id = "khobar", NameEn = "Al Khobar", NameAr = "الخبر", Latitude = 26.2794, Longitude = 50.2083, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "taif", NameEn = "Taif", NameAr = "الطائف", Latitude = 21.2703, Longitude = 40.4158, RadiusKm = 12, TileKm = 3 },
		new MapsCityPreset { Id = "buraidah", NameEn = "Buraidah", NameAr = "بريدة", Latitude = 26.3592, Longitude = 43.9818, RadiusKm = 12, TileKm = 3 },
		new MapsCityPreset { Id = "tabuk", NameEn = "Tabuk", NameAr = "تبوك", Latitude = 28.3835, Longitude = 36.5662, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "abha", NameEn = "Abha", NameAr = "أبها", Latitude = 18.2164, Longitude = 42.5053, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "khamis", NameEn = "Khamis Mushait", NameAr = "خميس مشيط", Latitude = 18.3093, Longitude = 42.7296, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "hail", NameEn = "Hail", NameAr = "حائل", Latitude = 27.5114, Longitude = 41.7208, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "hofuf", NameEn = "Al Ahsa (Hofuf)", NameAr = "الأحساء (الهفوف)", Latitude = 25.3833, Longitude = 49.5869, RadiusKm = 12, TileKm = 3 },
		new MapsCityPreset { Id = "jubail", NameEn = "Jubail", NameAr = "الجبيل", Latitude = 27.0046, Longitude = 49.6460, RadiusKm = 12, TileKm = 3 },
		new MapsCityPreset { Id = "yanbu", NameEn = "Yanbu", NameAr = "ينبع", Latitude = 24.0895, Longitude = 38.0618, RadiusKm = 10, TileKm = 2.5 },
		new MapsCityPreset { Id = "jazan", NameEn = "Jazan", NameAr = "جازان", Latitude = 16.8892, Longitude = 42.5511, RadiusKm = 8, TileKm = 2 },
		new MapsCityPreset { Id = "najran", NameEn = "Najran", NameAr = "نجران", Latitude = 17.5656, Longitude = 44.2289, RadiusKm = 10, TileKm = 2.5 }
	};

	/// <summary>Tile centres spaced tileKm apart whose square cell touches the circle around the centre.</summary>
	public static List<MapsGridTile> Plan(double latitude, double longitude, double radiusKm, double tileKm)
	{
		List<MapsGridTile> tiles = new List<MapsGridTile>();
		if (tileKm <= 0 || radiusKm <= 0)
		{
			return tiles;
		}
		double latStep = tileKm / 110.574;
		double lngStep = tileKm / (111.320 * Math.Max(0.01, Math.Cos(latitude * Math.PI / 180)));
		int steps = (int)Math.Ceiling(radiusKm / tileKm);
		double reach = radiusKm + tileKm * 0.7072; // a cell counts when any part of it is inside the circle
		for (int row = -steps; row <= steps; row++)
		{
			for (int column = -steps; column <= steps; column++)
			{
				double dy = row * tileKm;
				double dx = column * tileKm;
				if (Math.Sqrt(dx * dx + dy * dy) > reach)
				{
					continue;
				}
				tiles.Add(new MapsGridTile
				{
					Index = tiles.Count,
					Latitude = Math.Round(latitude + row * latStep, 6),
					Longitude = Math.Round(longitude + column * lngStep, 6)
				});
			}
		}
		return tiles;
	}

	/// <summary>Map zoom that shows about one tile on Google Maps' search panel.</summary>
	public static int AutoZoom(double tileKm)
	{
		if (tileKm <= 1)
		{
			return 16;
		}
		if (tileKm <= 2)
		{
			return 15;
		}
		if (tileKm <= 4)
		{
			return 14;
		}
		if (tileKm <= 8)
		{
			return 13;
		}
		return 12;
	}
}

/// <summary>Filters applied before an export (and in the preview).</summary>
internal sealed class MapsExportFilter
{
	public string Query = "";
	public double MinRating;
	public int MinReviews;
	public bool HasWebsite;
	public bool HasPhone;
	public bool HasEmail;
	public bool ValidEmailOnly;
	public bool HasSocial;
	public List<string> Categories = new List<string>();

	public bool Matches(string rating, string reviews, string website, string phone, string emails, string emailStatus, string category, bool hasSocial)
	{
		if (MinRating > 0 && MapsMerge.ParseDouble(rating) < MinRating)
		{
			return false;
		}
		if (MinReviews > 0 && MapsMerge.ParseInt(reviews) < MinReviews)
		{
			return false;
		}
		if (HasWebsite && string.IsNullOrWhiteSpace(website))
		{
			return false;
		}
		if (HasPhone && string.IsNullOrWhiteSpace(phone))
		{
			return false;
		}
		if (HasEmail && string.IsNullOrWhiteSpace(emails))
		{
			return false;
		}
		if (ValidEmailOnly && emailStatus != MapsEmailStatus.Valid)
		{
			return false;
		}
		if (HasSocial && !hasSocial)
		{
			return false;
		}
		if (Categories.Count > 0)
		{
			string value = (category ?? "").Trim();
			if (!Categories.Any(item => string.Equals(item.Trim(), value, StringComparison.OrdinalIgnoreCase)))
			{
				return false;
			}
		}
		return true;
	}
}

internal static class MapsEmailStatus
{
	public const string Valid = "valid";
	public const string NoMx = "no_mx";
	public const string Invalid = "invalid";
	public const string Unknown = "unknown";
	public const string None = "";

	/// <summary>The best status among a place's emails (valid beats no_mx beats unknown beats invalid).</summary>
	public static string Best(IEnumerable<string> statuses)
	{
		List<string> list = (statuses ?? Enumerable.Empty<string>()).ToList();
		if (list.Contains(Valid))
		{
			return Valid;
		}
		if (list.Contains(NoMx))
		{
			return NoMx;
		}
		if (list.Contains(Unknown))
		{
			return Unknown;
		}
		return list.Contains(Invalid) ? Invalid : None;
	}
}
