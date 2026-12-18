using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace YajesPlus.Crm;

/// <summary>Pure CRM rules (stages, lead score, filters, sorting). No UI, database or network, so it can be checked on its own.</summary>
internal static class CrmLogic
{
	public const string TimeFormat = "yyyy-MM-dd HH:mm";

	public const string StageNew = "new";

	public const string StageWon = "won";

	public const string StageLost = "lost";

	public const int MaxStages = 12;

	public const int MaxTags = 20;

	public const int MaxTagLength = 32;

	public static readonly string[] DefaultStageIds = { "new", "contacted", "interested", "negotiation", "won", "lost" };

	public static readonly string[] DefaultLostReasonIds = { "price", "no-response", "competitor", "not-interested", "wrong-number", "other" };

	public static List<CrmStage> DefaultStages()
	{
		return DefaultStageIds.Select(id => new CrmStage { Id = id, Name = "" }).ToList();
	}

	public static List<CrmStage> DefaultLostReasons()
	{
		return DefaultLostReasonIds.Select(id => new CrmStage { Id = id, Name = "" }).ToList();
	}

	/// <summary>Cleans a stage list from the UI: unique ids, trimmed names, at most <see cref="MaxStages"/>, New first, Won and Lost always present.</summary>
	public static List<CrmStage> NormalizeStages(IEnumerable<CrmStage> stages)
	{
		List<CrmStage> result = NormalizeOptions(stages, MaxStages);
		if (!result.Any(stage => stage.Id == StageNew))
		{
			result.Insert(0, new CrmStage { Id = StageNew });
		}
		if (!result.Any(stage => stage.Id == StageWon))
		{
			result.Add(new CrmStage { Id = StageWon });
		}
		if (!result.Any(stage => stage.Id == StageLost))
		{
			result.Add(new CrmStage { Id = StageLost });
		}
		return result;
	}

	/// <summary>Cleans a lost-reason list; falls back to the built-in reasons when empty.</summary>
	public static List<CrmStage> NormalizeLostReasons(IEnumerable<CrmStage> reasons)
	{
		List<CrmStage> result = NormalizeOptions(reasons, 20);
		return result.Count == 0 ? DefaultLostReasons() : result;
	}

	private static List<CrmStage> NormalizeOptions(IEnumerable<CrmStage> items, int max)
	{
		List<CrmStage> result = new List<CrmStage>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (CrmStage item in items ?? Enumerable.Empty<CrmStage>())
		{
			if (item == null)
			{
				continue;
			}
			string name = Clip((item.Name ?? "").Trim(), 40);
			string id = Slug(item.Id);
			if (id.Length == 0)
			{
				id = Slug(name);
			}
			if (id.Length == 0)
			{
				id = "s" + (result.Count + 1).ToString(CultureInfo.InvariantCulture);
			}
			string unique = id;
			int n = 2;
			while (!seen.Add(unique))
			{
				unique = id + "-" + n.ToString(CultureInfo.InvariantCulture);
				n++;
			}
			result.Add(new CrmStage { Id = unique, Name = name });
			if (result.Count >= max)
			{
				break;
			}
		}
		return result;
	}

	/// <summary>Lower-case id made of ASCII letters, digits and dashes; Arabic or other names get a short hash id.</summary>
	public static string Slug(string value)
	{
		string text = (value ?? "").Trim().ToLowerInvariant();
		StringBuilder builder = new StringBuilder();
		bool other = false;
		foreach (char c in text)
		{
			if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
			{
				builder.Append(c);
			}
			else if (c == '-' || c == '_' || c == ' ')
			{
				if (builder.Length > 0 && builder[builder.Length - 1] != '-')
				{
					builder.Append('-');
				}
			}
			else if (!char.IsWhiteSpace(c))
			{
				other = true;
			}
		}
		string slug = builder.ToString().Trim('-');
		if (slug.Length == 0 && other)
		{
			unchecked
			{
				uint hash = 2166136261;
				foreach (char c in text)
				{
					hash = (hash ^ c) * 16777619;
				}
				slug = "x" + hash.ToString("x8", CultureInfo.InvariantCulture);
			}
		}
		return slug.Length > 40 ? slug.Substring(0, 40) : slug;
	}

	public static CrmWeights NormalizeWeights(CrmWeights weights)
	{
		CrmWeights source = weights ?? new CrmWeights();
		return new CrmWeights
		{
			Website = Clamp(source.Website, 0, 100),
			Email = Clamp(source.Email, 0, 100),
			Rating = Clamp(source.Rating, 0, 100),
			Reviews = Clamp(source.Reviews, 0, 100),
			Replied = Clamp(source.Replied, 0, 100),
			ReviewTarget = Clamp(source.ReviewTarget, 1, 100000)
		};
	}

	/// <summary>The lead score: website + email + replied in full, rating as a share of 5 stars, reviews as a share of the review target.</summary>
	public static int Score(CrmRecord record, CrmWeights weights)
	{
		if (record == null)
		{
			return 0;
		}
		CrmWeights w = NormalizeWeights(weights);
		double points = 0;
		if (!string.IsNullOrWhiteSpace(record.Website))
		{
			points += w.Website;
		}
		if (!string.IsNullOrWhiteSpace(record.Email))
		{
			points += w.Email;
		}
		if (record.Rating > 0)
		{
			points += w.Rating * Math.Min(5.0, record.Rating) / 5.0;
		}
		if (record.Reviews > 0)
		{
			points += w.Reviews * Math.Min(1.0, record.Reviews / (double)w.ReviewTarget);
		}
		if (record.Replied)
		{
			points += w.Replied;
		}
		return (int)Math.Round(points, MidpointRounding.AwayFromZero);
	}

	public static int MaxScore(CrmWeights weights)
	{
		CrmWeights w = NormalizeWeights(weights);
		return w.Website + w.Email + w.Rating + w.Reviews + w.Replied;
	}

	/// <summary>Key used to match the same number written differently (0501234567, +966 50 123 4567): the last 9 digits.</summary>
	public static string PhoneKey(string phone)
	{
		string digits = Digits(phone);
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return digits.Length > 9 ? digits.Substring(digits.Length - 9) : digits;
	}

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
		return builder.ToString();
	}

	/// <summary>Best guess of the city in a Google Maps address ("King Fahd Rd, Al Olaya, Riyadh 12211, Saudi Arabia" gives Riyadh).</summary>
	public static string CityFromAddress(string address)
	{
		if (string.IsNullOrWhiteSpace(address))
		{
			return "";
		}
		List<string> parts = address.Split(new[] { ',', '،' }, StringSplitOptions.RemoveEmptyEntries)
			.Select(part => part.Trim())
			.Where(part => part.Length > 0)
			.ToList();
		if (parts.Count == 0)
		{
			return "";
		}
		// Drop a trailing country (no digits) when there is more than street + city.
		if (parts.Count >= 3 && !parts[parts.Count - 1].Any(char.IsDigit))
		{
			parts.RemoveAt(parts.Count - 1);
		}
		for (int i = parts.Count - 1; i >= 0; i--)
		{
			string city = new string(parts[i].Where(c => !char.IsDigit(c)).ToArray()).Trim(' ', '-', '.');
			if (city.Length >= 2 && (i > 0 || parts.Count == 1))
			{
				return city;
			}
		}
		return "";
	}

	public static DateTime? ParseLocal(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}
		if (DateTime.TryParseExact(value.Trim(), TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime exact))
		{
			return exact;
		}
		if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal, out DateTime any))
		{
			return any.ToLocalTime();
		}
		return null;
	}

	public static string FormatLocal(DateTime value)
	{
		return value.ToString(TimeFormat, CultureInfo.InvariantCulture);
	}

	/// <summary>The later of two local times (either may be empty).</summary>
	public static string Latest(string first, string second)
	{
		DateTime? a = ParseLocal(first);
		DateTime? b = ParseLocal(second);
		if (a == null)
		{
			return b == null ? "" : FormatLocal(b.Value);
		}
		if (b == null || a.Value >= b.Value)
		{
			return FormatLocal(a.Value);
		}
		return FormatLocal(b.Value);
	}

	/// <summary>Due time of a "follow up in N days" reminder: N days from today at the given HH:mm.</summary>
	public static DateTime FollowUpDue(DateTime now, int days, string time)
	{
		int clamped = Clamp(days, 0, 3650);
		TimeSpan at = new TimeSpan(10, 0, 0);
		if (!string.IsNullOrWhiteSpace(time) && TimeSpan.TryParseExact(time.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan parsed) && parsed < TimeSpan.FromDays(1))
		{
			at = parsed;
		}
		DateTime due = now.Date.AddDays(clamped).Add(at);
		if (clamped == 0 && due < now)
		{
			due = now.AddMinutes(5);
			due = new DateTime(due.Year, due.Month, due.Day, due.Hour, due.Minute, 0);
		}
		return due;
	}

	public static List<string> NormalizeTags(IEnumerable<string> tags)
	{
		List<string> result = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string raw in tags ?? Enumerable.Empty<string>())
		{
			string tag = NormalizeTag(raw);
			if (tag.Length == 0 || !seen.Add(tag))
			{
				continue;
			}
			result.Add(tag);
			if (result.Count >= MaxTags)
			{
				break;
			}
		}
		return result;
	}

	public static string NormalizeTag(string value)
	{
		string tag = string.Join(" ", (value ?? "").Split(new[] { ' ', '\t', '\r', '\n', ',', '،' }, StringSplitOptions.RemoveEmptyEntries)).Trim().TrimStart('#');
		return Clip(tag, MaxTagLength);
	}

	public static bool Matches(CrmRecord record, CrmFilter filter, DateTime now)
	{
		if (record == null)
		{
			return false;
		}
		if (filter == null)
		{
			return true;
		}
		string kind = (filter.Kind ?? "all").ToLowerInvariant();
		if ((kind == "lead" || kind == "contact") && !string.Equals(record.Kind, kind, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string query = (filter.Query ?? "").Trim();
		if (query.Length > 0)
		{
			string queryDigits = Digits(query);
			bool found = Contains(record.Name, query) || Contains(record.Category, query) || Contains(record.Address, query)
				|| Contains(record.Website, query) || Contains(record.Email, query) || Contains(record.Source, query)
				|| record.Tags.Any(tag => Contains(tag, query))
				|| (queryDigits.Length >= 3 && Digits(record.Phone).Contains(queryDigits));
			if (!found)
			{
				return false;
			}
		}
		if (!string.IsNullOrWhiteSpace(filter.City) && !AnyTerm(filter.City, term => Contains(record.City, term) || Contains(record.Address, term)))
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(filter.Category) && !AnyTerm(filter.Category, term => Contains(record.Category, term)))
		{
			return false;
		}
		if (filter.RatingMin.HasValue && filter.RatingMin.Value > 0 && record.Rating < filter.RatingMin.Value)
		{
			return false;
		}
		if (filter.ReviewsMin.HasValue && filter.ReviewsMin.Value > 0 && record.Reviews < filter.ReviewsMin.Value)
		{
			return false;
		}
		if (!YesNo(filter.HasWebsite, !string.IsNullOrWhiteSpace(record.Website)))
		{
			return false;
		}
		if (!YesNo(filter.HasEmail, !string.IsNullOrWhiteSpace(record.Email)))
		{
			return false;
		}
		if (!YesNo(filter.HasPhone, Digits(record.Phone).Length >= 6))
		{
			return false;
		}
		List<string> tags = NormalizeTags(filter.Tags);
		if (tags.Count > 0)
		{
			HashSet<string> has = new HashSet<string>(record.Tags ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
			bool all = string.Equals(filter.TagMode, "all", StringComparison.OrdinalIgnoreCase);
			if (all ? !tags.All(has.Contains) : !tags.Any(has.Contains))
			{
				return false;
			}
		}
		if (filter.Stages != null && filter.Stages.Count > 0 && !filter.Stages.Contains(record.Stage ?? "", StringComparer.Ordinal))
		{
			return false;
		}
		string contacted = (filter.Contacted ?? "any").ToLowerInvariant();
		if (contacted != "any" && contacted.Length > 0)
		{
			DateTime? last = ParseLocal(record.LastContacted);
			DateTime since = now.AddDays(-Math.Max(0, filter.ContactedDays));
			switch (contacted)
			{
			case "never":
				if (last != null)
				{
					return false;
				}
				break;
			case "within":
				if (last == null || last.Value < since)
				{
					return false;
				}
				break;
			case "older":
				if (last != null && last.Value >= since)
				{
					return false;
				}
				break;
			}
		}
		if (filter.ScoreMin.HasValue && record.Score < filter.ScoreMin.Value)
		{
			return false;
		}
		if (filter.ScoreMax.HasValue && record.Score > filter.ScoreMax.Value)
		{
			return false;
		}
		return true;
	}

	/// <summary>Sorts by score, name, rating, reviews, lastContacted, stage (pipeline order) or nextReminder.</summary>
	public static List<CrmRecord> Sort(IEnumerable<CrmRecord> records, string key, int direction, IList<CrmStage> stages)
	{
		int dir = direction < 0 ? -1 : 1;
		List<CrmRecord> list = (records ?? Enumerable.Empty<CrmRecord>()).ToList();
		Dictionary<string, int> order = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int i = 0; stages != null && i < stages.Count; i++)
		{
			order[stages[i].Id] = i;
		}
		Comparison<CrmRecord> byName = (a, b) => string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.CurrentCultureIgnoreCase);
		Comparison<CrmRecord> primary;
		switch ((key ?? "score").ToLowerInvariant())
		{
		case "name":
			primary = byName;
			break;
		case "rating":
			primary = (a, b) => a.Rating.CompareTo(b.Rating);
			break;
		case "reviews":
			primary = (a, b) => a.Reviews.CompareTo(b.Reviews);
			break;
		case "lastcontacted":
			primary = (a, b) => Nullable.Compare(ParseLocal(a.LastContacted), ParseLocal(b.LastContacted));
			break;
		case "nextreminder":
			primary = (a, b) => Nullable.Compare(ParseLocal(a.NextReminder), ParseLocal(b.NextReminder));
			break;
		case "stage":
			primary = (a, b) => (order.TryGetValue(a.Stage ?? "", out int x) ? x : 99).CompareTo(order.TryGetValue(b.Stage ?? "", out int y) ? y : 99);
			break;
		default:
			primary = (a, b) => a.Score.CompareTo(b.Score);
			break;
		}
		// Stable: equal values keep name order.
		List<CrmRecord> byNameFirst = list.OrderBy(r => r.Name ?? "", StringComparer.CurrentCultureIgnoreCase).ToList();
		Dictionary<CrmRecord, int> position = new Dictionary<CrmRecord, int>();
		for (int i = 0; i < byNameFirst.Count; i++)
		{
			position[byNameFirst[i]] = i;
		}
		byNameFirst.Sort((a, b) =>
		{
			int c = primary(a, b) * dir;
			return c != 0 ? c : position[a].CompareTo(position[b]);
		});
		return byNameFirst;
	}

	private static bool YesNo(string mode, bool value)
	{
		switch ((mode ?? "any").ToLowerInvariant())
		{
		case "yes":
			return value;
		case "no":
			return !value;
		default:
			return true;
		}
	}

	/// <summary>Comma-separated terms match when any one matches ("Riyadh, Jeddah").</summary>
	private static bool AnyTerm(string terms, Func<string, bool> test)
	{
		string[] list = terms.Split(new[] { ',', '،' }, StringSplitOptions.RemoveEmptyEntries).Select(term => term.Trim()).Where(term => term.Length > 0).ToArray();
		return list.Length == 0 || list.Any(test);
	}

	private static bool Contains(string value, string term)
	{
		return !string.IsNullOrEmpty(value) && CultureInfo.InvariantCulture.CompareInfo.IndexOf(value, term, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
	}

	public static int Clamp(int value, int min, int max)
	{
		return value < min ? min : value > max ? max : value;
	}

	public static string Clip(string value, int max)
	{
		string text = value ?? "";
		return text.Length > max ? text.Substring(0, max) : text;
	}
}
