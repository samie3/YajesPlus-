using System;
using System.Collections.Generic;
using System.Linq;

namespace YajesPlus.Contacts;

/// <summary>One person in a saved list: the number as it was in the contacts, and the name it had then.</summary>
public sealed class ContactListMember
{
	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";
}

/// <summary>A saved list (label) of contacts. A contact can be in any number of lists.</summary>
public sealed class ContactList
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public List<ContactListMember> Members { get; set; } = new List<ContactListMember>();

	public DateTime Created { get; set; }

	public DateTime Updated { get; set; }

	/// <summary>1.0.26: set for a rule list ("smart list"): its members are the contacts that match, worked out again
	/// from the contacts store after every import and before every send. Null for a list the user fills by hand.</summary>
	public ContactListRule Rule { get; set; }
}

/// <summary>1.0.26: the conditions of a rule list. Every condition that is set must match (AND); an empty one is ignored.</summary>
public sealed class ContactListRule
{
	public string City { get; set; } = "";

	public string Category { get; set; } = "";

	/// <summary>Where the contact came from: maps, contacts-list, list, whatsapp, google, file.</summary>
	public string Source { get; set; } = "";

	public string Tag { get; set; } = "";

	/// <summary>Added to the contacts in the last N days (0 = any time).</summary>
	public int AddedDays { get; set; }

	/// <summary>Words that must be in the name, category or city.</summary>
	public string Text { get; set; } = "";

	public bool IsEmpty => string.IsNullOrWhiteSpace(City) && string.IsNullOrWhiteSpace(Category) && string.IsNullOrWhiteSpace(Source)
		&& string.IsNullOrWhiteSpace(Tag) && AddedDays <= 0 && string.IsNullOrWhiteSpace(Text);
}

/// <summary>
/// Who a campaign goes to. Mode "all" = every contact (only when the user chose it); mode "pick" = the union of the
/// chosen lists plus the people added one by one, minus the people taken out one by one. For group campaigns,
/// mode "pick" = the chosen group ids.
/// </summary>
public sealed class AudienceSelection
{
	public const string All = "all";

	public const string Pick = "pick";

	public string Mode { get; set; } = Pick;

	public List<string> Lists { get; set; } = new List<string>();

	public List<string> Add { get; set; } = new List<string>();

	public List<string> Remove { get; set; } = new List<string>();

	public List<string> Groups { get; set; } = new List<string>();

	public bool IsAll => string.Equals(Mode, All, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Everything saved about audiences: the lists and the last choice per campaign kind (contacts / groups).</summary>
public sealed class ContactListData
{
	public int Version { get; set; } = 1;

	public List<ContactList> Lists { get; set; } = new List<ContactList>();

	public Dictionary<string, AudienceSelection> Last { get; set; } = new Dictionary<string, AudienceSelection>(StringComparer.OrdinalIgnoreCase);
}

/// <summary>List editing and audience resolution, without any UI or storage (tested in tools/tests/contact-lists).</summary>
public static class ContactLists
{
	public const int MaxLists = 500;

	public const int MaxNameLength = 60;

	public const int MaxMembers = 100000;

	/// <summary>Key used to compare two numbers: digits only, any digit script, 00 prefix removed.</summary>
	public static string Key(string phone)
	{
		return ContactTextParser.NormalizeKey(phone ?? "");
	}

	/// <summary>1.0.26: the number as it is sent (Saudi forms 05.., 5.., 966.., +966 0.., 00966.. become one),
	/// so one person picked through several lists, smart lists and by hand gets the message once.</summary>
	public static string SendKey(string phone)
	{
		string sent = PhoneNormalizer.Normalize(phone ?? "");
		return sent.Length > 0 ? sent : Key(phone);
	}

	/// <summary>Keeps the first of every number that is sent the same way.</summary>
	public static List<T> DistinctBySend<T>(IEnumerable<T> items, Func<T, string> phone)
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		List<T> result = new List<T>();
		foreach (T item in items ?? Enumerable.Empty<T>())
		{
			string key = SendKey(phone(item));
			if (key.Length == 0 || seen.Add(key))
			{
				result.Add(item);
			}
		}
		return result;
	}

	public static string CleanName(string name)
	{
		string clean = string.Join(" ", (name ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		return clean.Length > MaxNameLength ? clean.Substring(0, MaxNameLength) : clean;
	}

	public static ContactList Find(ContactListData data, string id)
	{
		return data?.Lists?.FirstOrDefault(list => list != null && string.Equals(list.Id, id, StringComparison.Ordinal));
	}

	/// <summary>True when another list already has this name (case and spacing ignored).</summary>
	public static bool NameTaken(ContactListData data, string name, string exceptId)
	{
		string clean = CleanName(name);
		return data.Lists.Any(list => list != null && !string.Equals(list.Id, exceptId, StringComparison.Ordinal)
			&& string.Equals(CleanName(list.Name), clean, StringComparison.CurrentCultureIgnoreCase));
	}

	public static ContactList Create(ContactListData data, string name, IEnumerable<ContactListMember> members, DateTime now)
	{
		string clean = CleanName(name);
		if (clean.Length == 0)
		{
			throw new ArgumentException("name");
		}
		ContactList list = new ContactList
		{
			Id = "l" + Guid.NewGuid().ToString("N").Substring(0, 12),
			Name = clean,
			Created = now,
			Updated = now
		};
		AddMembers(list, members, now);
		data.Lists.Add(list);
		return list;
	}

	/// <summary>Adds members not in the list yet (same number = same person). Returns how many were added.</summary>
	public static int AddMembers(ContactList list, IEnumerable<ContactListMember> members, DateTime now)
	{
		HashSet<string> keys = new HashSet<string>(list.Members.Select(member => Key(member.Phone)), StringComparer.Ordinal);
		int added = 0;
		foreach (ContactListMember member in members ?? Enumerable.Empty<ContactListMember>())
		{
			string key = Key(member?.Phone);
			if (key.Length < 6 || list.Members.Count >= MaxMembers || !keys.Add(key))
			{
				continue;
			}
			list.Members.Add(new ContactListMember { Phone = (member.Phone ?? "").Trim(), Name = (member.Name ?? "").Trim() });
			added++;
		}
		if (added > 0)
		{
			list.Updated = now;
		}
		return added;
	}

	public static int RemoveMembers(ContactList list, IEnumerable<string> phones, DateTime now)
	{
		HashSet<string> keys = new HashSet<string>((phones ?? Enumerable.Empty<string>()).Select(Key), StringComparer.Ordinal);
		int removed = list.Members.RemoveAll(member => keys.Contains(Key(member.Phone)));
		if (removed > 0)
		{
			list.Updated = now;
		}
		return removed;
	}

	/// <summary>
	/// The people a contacts campaign goes to, in contacts order first, then list members that are not in the
	/// contacts (in list order). Each number once. Empty when nothing was chosen.
	/// </summary>
	public static List<ContactListMember> Resolve(AudienceSelection selection, IList<ContactListMember> contacts, ContactListData data)
	{
		List<ContactListMember> result = new List<ContactListMember>();
		if (selection == null)
		{
			return result;
		}
		contacts = contacts ?? new List<ContactListMember>();
		HashSet<string> removed = new HashSet<string>((selection.Remove ?? new List<string>()).Select(Key), StringComparer.Ordinal);
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		if (selection.IsAll)
		{
			foreach (ContactListMember contact in contacts)
			{
				string key = Key(contact?.Phone);
				if (key.Length > 0 && !removed.Contains(key) && seen.Add(SendKey(contact.Phone)))
				{
					result.Add(contact);
				}
			}
			return result;
		}
		HashSet<string> wanted = new HashSet<string>(StringComparer.Ordinal);
		List<ContactListMember> extra = new List<ContactListMember>();
		foreach (string id in selection.Lists ?? new List<string>())
		{
			ContactList list = Find(data, id);
			if (list == null)
			{
				continue;
			}
			foreach (ContactListMember member in list.Members)
			{
				string key = Key(member.Phone);
				if (key.Length > 0 && wanted.Add(key))
				{
					extra.Add(member);
				}
			}
		}
		foreach (string phone in selection.Add ?? new List<string>())
		{
			string key = Key(phone);
			if (key.Length > 0 && wanted.Add(key))
			{
				extra.Add(new ContactListMember { Phone = phone, Name = "" });
			}
		}
		foreach (ContactListMember contact in contacts)
		{
			string key = Key(contact?.Phone);
			if (key.Length > 0 && wanted.Contains(key) && !removed.Contains(key) && seen.Add(SendKey(contact.Phone)))
			{
				result.Add(contact);
			}
		}
		foreach (ContactListMember member in extra)
		{
			string key = Key(member.Phone);
			if (key.Length > 0 && !removed.Contains(key) && seen.Add(SendKey(member.Phone)))
			{
				result.Add(member);
			}
		}
		return result;
	}

	/// <summary>Drops list ids that no longer exist, so a remembered choice never points at a deleted list.</summary>
	public static AudienceSelection Clean(AudienceSelection selection, ContactListData data)
	{
		AudienceSelection clean = new AudienceSelection
		{
			Mode = selection != null && selection.IsAll ? AudienceSelection.All : AudienceSelection.Pick
		};
		if (selection == null)
		{
			return clean;
		}
		clean.Lists = (selection.Lists ?? new List<string>()).Where(id => Find(data, id) != null).Distinct(StringComparer.Ordinal).ToList();
		clean.Add = DistinctPhones(selection.Add);
		clean.Remove = DistinctPhones(selection.Remove);
		clean.Groups = (selection.Groups ?? new List<string>()).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).Take(MaxMembers).ToList();
		return clean;
	}

	private static List<string> DistinctPhones(IEnumerable<string> phones)
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		List<string> result = new List<string>();
		foreach (string phone in phones ?? Enumerable.Empty<string>())
		{
			string key = Key(phone);
			if (key.Length > 0 && seen.Add(key) && result.Count < MaxMembers)
			{
				result.Add((phone ?? "").Trim());
			}
		}
		return result;
	}
}
