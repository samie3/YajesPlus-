using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace YajesPlus.Contacts;

/// <summary>One contact of the store with the fields a rule list filters on.</summary>
public sealed class ContactRecord
{
	public string E164 { get; set; } = "";

	public string Name { get; set; } = "";

	public string City { get; set; } = "";

	public string Category { get; set; } = "";

	public string Source { get; set; } = "";

	/// <summary>Comma separated.</summary>
	public string Tags { get; set; } = "";

	/// <summary>UTC, ISO 8601 (yyyy-MM-ddTHH:mm:ssZ).</summary>
	public string CreatedAt { get; set; } = "";

	public bool OptOut { get; set; }

	public bool InList { get; set; }
}

/// <summary>A value found in the contacts and how many contacts have it (filter suggestions of the rule list dialog).</summary>
public sealed class ContactFacet
{
	public string Value { get; set; } = "";

	public int Count { get; set; }
}

/// <summary>
/// 1.0.26 (P1): rule lists ("smart lists"). Pure matching, no storage and no UI, tested in CI (tools/tests/contact-rules).
/// Text is compared the way ContactImportPlanner.Fold does (case, spaces, tatweel, alef / taa marbuta / yaa forms), so
/// "الرياض" matches "الرياض " and "Riyadh" matches "riyadh". Opted-out contacts never match.
/// </summary>
public static class ContactRules
{
	public const int MaxAddedDays = 3650;

	public static bool Matches(ContactRecord record, ContactListRule rule, DateTime utcNow)
	{
		if (record == null || rule == null || rule.IsEmpty || record.OptOut || string.IsNullOrEmpty(record.E164))
		{
			return false;
		}
		if (!Same(record.City, rule.City) || !Same(record.Category, rule.Category) || !Same(record.Source, rule.Source))
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(rule.Tag))
		{
			string tag = Fold(rule.Tag);
			if (!SplitTags(record.Tags).Any(item => Fold(item) == tag))
			{
				return false;
			}
		}
		if (rule.AddedDays > 0)
		{
			DateTime created;
			if (!DateTime.TryParse(record.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out created))
			{
				return false;
			}
			if (created < utcNow.AddDays(-Math.Min(rule.AddedDays, MaxAddedDays)))
			{
				return false;
			}
		}
		if (!string.IsNullOrWhiteSpace(rule.Text))
		{
			string haystack = Fold(record.Name + " " + record.Category + " " + record.City + " " + record.Tags);
			foreach (string word in Fold(rule.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
			{
				if (haystack.IndexOf(word, StringComparison.Ordinal) < 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>The members of a rule list, in store order, each number once.</summary>
	public static List<ContactListMember> Members(IEnumerable<ContactRecord> records, ContactListRule rule, DateTime utcNow, int max = ContactLists.MaxMembers)
	{
		List<ContactListMember> members = new List<ContactListMember>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (ContactRecord record in records ?? Enumerable.Empty<ContactRecord>())
		{
			if (members.Count >= max)
			{
				break;
			}
			if (Matches(record, rule, utcNow) && seen.Add(record.E164))
			{
				members.Add(new ContactListMember { Phone = record.E164, Name = record.Name ?? "" });
			}
		}
		return members;
	}

	/// <summary>Cleans a rule from the page: trims, caps lengths and days. Throws with a plain message when nothing is set.</summary>
	public static ContactListRule Clean(ContactListRule rule, Func<string, string, string> text)
	{
		ContactListRule clean = new ContactListRule
		{
			City = Cap(rule?.City, 80),
			Category = Cap(rule?.Category, 80),
			Source = Cap(rule?.Source, 40),
			Tag = Cap(rule?.Tag, 60),
			AddedDays = Math.Max(0, Math.Min(MaxAddedDays, rule?.AddedDays ?? 0)),
			Text = Cap(rule?.Text, 80)
		};
		if (clean.IsEmpty)
		{
			throw new InvalidOperationException(text("Choose at least one condition (city, category, source, tag, date added or words).", "اختر شرطًا واحدًا على الأقل (المدينة أو التصنيف أو المصدر أو الوسم أو تاريخ الإضافة أو كلمات)."));
		}
		return clean;
	}

	/// <summary>Distinct values of one field with counts, most common first (empty values left out).</summary>
	public static List<ContactFacet> Facet(IEnumerable<ContactRecord> records, Func<ContactRecord, IEnumerable<string>> values, int max = 200)
	{
		Dictionary<string, ContactFacet> facets = new Dictionary<string, ContactFacet>(StringComparer.Ordinal);
		foreach (ContactRecord record in records ?? Enumerable.Empty<ContactRecord>())
		{
			if (record.OptOut)
			{
				continue;
			}
			foreach (string raw in values(record) ?? Enumerable.Empty<string>())
			{
				string value = (raw ?? "").Trim();
				if (value.Length == 0)
				{
					continue;
				}
				string key = Fold(value);
				ContactFacet facet;
				if (!facets.TryGetValue(key, out facet))
				{
					facets[key] = facet = new ContactFacet { Value = value };
				}
				facet.Count++;
			}
		}
		return facets.Values.OrderByDescending(item => item.Count).ThenBy(item => item.Value, StringComparer.CurrentCulture).Take(max).ToList();
	}

	public static IEnumerable<string> SplitTags(string tags)
	{
		return (tags ?? "").Split(new[] { ',', '،', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).Where(item => item.Length > 0);
	}

	private static bool Same(string value, string wanted)
	{
		return string.IsNullOrWhiteSpace(wanted) || Fold(value) == Fold(wanted);
	}

	private static string Fold(string value)
	{
		return ContactImportPlanner.Fold(value ?? "");
	}

	private static string Cap(string value, int max)
	{
		string clean = string.Join(" ", (value ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		return clean.Length > max ? clean.Substring(0, max) : clean;
	}
}
