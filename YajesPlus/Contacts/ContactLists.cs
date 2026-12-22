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
}

/// <summary>One group in a saved group list: its WhatsApp id ("...@g.us", or the name when a row has no id) and the
/// name it had then.</summary>
public sealed class GroupListItem
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";
}

/// <summary>1.0.21: a saved list of WhatsApp groups, for group campaigns (picked once, chosen again in one click).</summary>
public sealed class GroupList
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public List<GroupListItem> Groups { get; set; } = new List<GroupListItem>();

	public DateTime Created { get; set; }

	public DateTime Updated { get; set; }
}

/// <summary>
/// Who a campaign goes to. Mode "all" = every contact (only when the user chose it); mode "pick" = the union of the
/// chosen lists plus the people added one by one, minus the people taken out one by one. For group campaigns,
/// mode "pick" = the chosen group ids plus the groups of the chosen group lists.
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

	/// <summary>1.0.21: saved group lists chosen for a group campaign.</summary>
	public List<string> GroupLists { get; set; } = new List<string>();

	public bool IsAll => string.Equals(Mode, All, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Everything saved about audiences: the lists and the last choice per campaign kind (contacts / groups).</summary>
public sealed class ContactListData
{
	public int Version { get; set; } = 1;

	public List<ContactList> Lists { get; set; } = new List<ContactList>();

	/// <summary>1.0.21: saved group lists.</summary>
	public List<GroupList> GroupLists { get; set; } = new List<GroupList>();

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
				if (key.Length > 0 && !removed.Contains(key) && seen.Add(key))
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
			if (key.Length > 0 && wanted.Contains(key) && !removed.Contains(key) && seen.Add(key))
			{
				result.Add(contact);
			}
		}
		foreach (ContactListMember member in extra)
		{
			string key = Key(member.Phone);
			if (!removed.Contains(key) && seen.Add(key))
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
		clean.GroupLists = (selection.GroupLists ?? new List<string>()).Where(id => FindGroupList(data, id) != null).Distinct(StringComparer.Ordinal).ToList();
		return clean;
	}

	// ----- 1.0.21: saved group lists -----

	public static GroupList FindGroupList(ContactListData data, string id)
	{
		return data?.GroupLists?.FirstOrDefault(list => list != null && string.Equals(list.Id, id, StringComparison.Ordinal));
	}

	/// <summary>True when another group list already has this name (case and spacing ignored). Contact lists and group
	/// lists are named separately.</summary>
	public static bool GroupListNameTaken(ContactListData data, string name, string exceptId)
	{
		string clean = CleanName(name);
		return (data.GroupLists ?? new List<GroupList>()).Any(list => list != null && !string.Equals(list.Id, exceptId, StringComparison.Ordinal)
			&& string.Equals(CleanName(list.Name), clean, StringComparison.CurrentCultureIgnoreCase));
	}

	/// <summary>A new group list with these groups (each id once, empty ids dropped, in the order given).</summary>
	public static GroupList CreateGroupList(ContactListData data, string name, IEnumerable<GroupListItem> groups, DateTime now)
	{
		string clean = CleanName(name);
		if (clean.Length == 0)
		{
			throw new ArgumentException("name");
		}
		GroupList list = new GroupList
		{
			Id = "g" + Guid.NewGuid().ToString("N").Substring(0, 12),
			Name = clean,
			Created = now,
			Updated = now
		};
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (GroupListItem group in groups ?? Enumerable.Empty<GroupListItem>())
		{
			string id = (group?.Id ?? "").Trim();
			if (id.Length == 0 || list.Groups.Count >= MaxMembers || !seen.Add(id))
			{
				continue;
			}
			list.Groups.Add(new GroupListItem { Id = id, Name = (group.Name ?? "").Trim() });
		}
		data.GroupLists = data.GroupLists ?? new List<GroupList>();
		data.GroupLists.Add(list);
		return list;
	}

	/// <summary>The group ids a group campaign goes to: the chosen groups, then the groups of the chosen lists, each once.
	/// Null for "all groups"; empty when nothing was chosen.</summary>
	public static List<string> ResolveGroups(AudienceSelection selection, ContactListData data)
	{
		if (selection != null && selection.IsAll)
		{
			return null;
		}
		List<string> result = new List<string>();
		if (selection == null)
		{
			return result;
		}
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (string id in selection.Groups ?? new List<string>())
		{
			if (!string.IsNullOrWhiteSpace(id) && seen.Add(id.Trim()))
			{
				result.Add(id.Trim());
			}
		}
		foreach (string listId in selection.GroupLists ?? new List<string>())
		{
			GroupList list = FindGroupList(data, listId);
			foreach (GroupListItem group in list?.Groups ?? new List<GroupListItem>())
			{
				if (!string.IsNullOrWhiteSpace(group.Id) && seen.Add(group.Id))
				{
					result.Add(group.Id);
				}
			}
		}
		return result;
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
