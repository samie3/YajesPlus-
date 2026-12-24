using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using YajesPlus.Contacts;

namespace YajesPlus.Mac.Data;

/// <summary>One saved contact as the pages see it. <see cref="Row"/> is the database row id: stable, so an edit or delete
/// always reaches the contact the user meant (Windows uses the grid row index for the same field).</summary>
public sealed class MacContact
{
	public long Row { get; set; }

	public string E164 { get; set; } = "";

	public string Name { get; set; } = "";

	public string City { get; set; } = "";

	public string Source { get; set; } = "";

	/// <summary>Comma separated (1.0.26 store column).</summary>
	public string Tags { get; set; } = "";

	public bool OptedOut { get; set; }

	public string Phone => "+" + E164;
}

/// <summary>
/// 1.0.25: the Mac's contacts. One central database (contacts.db, the Windows schema and code: ContactStore.cs, linked),
/// one row per person keyed by the E.164 number, so 0501234567, +966 50 123 4567 and 00966501234567 are one contact.
/// Every way in (paste, file import, the Send page) goes through ContactImportPlanner + ContactStore.Commit, so dedup and
/// the import history are the same as on Windows. Saved lists are contact-lists.json (ContactLists.cs, linked), the block
/// list is blocklist.txt (one number per line, as on Windows).
/// 1.0.28 (parity with Windows 1.0.26): the Contacts list is the store's rows with in_list = 1. Removing a contact (or
/// clearing the list) keeps its row with in_list = 0, so nothing is lost and "Restore removed" brings it back; importing
/// or pasting a removed number puts it back in the list. Smart lists (rule lists) are worked out from the store.
/// </summary>
internal sealed class MacContacts
{
	private static readonly JsonSerializerSettings ListJson = new JsonSerializerSettings
	{
		ContractResolver = new CamelCasePropertyNamesContractResolver(),
		NullValueHandling = NullValueHandling.Ignore
	};

	private readonly object sync = new object();

	private ContactListData lists;

	public ContactStore Store { get; }

	public string DatabasePath { get; }

	public static string ListsPath => Path.Combine(MacPaths.DataFolder, "contact-lists.json");

	public static string BlockListPath => Path.Combine(MacPaths.DataFolder, "blocklist.txt");

	private static bool Arabic => MacSettings.Current.Arabic;

	private static string T(string en, string ar) => Arabic ? ar : en;

	public MacContacts(string databasePath = null)
	{
		DatabasePath = databasePath ?? Path.Combine(MacPaths.DataFolder, "contacts.db");
		Store = new ContactStore(DatabasePath);
	}

	private SqliteConnection Open()
	{
		SqliteConnection connection = new SqliteConnection("Data Source=" + DatabasePath + ";Pooling=False");
		connection.Open();
		using (SqliteCommand pragma = new SqliteCommand("PRAGMA busy_timeout = 5000", connection))
		{
			pragma.ExecuteNonQuery();
		}
		return connection;
	}

	public static string Normalize(string phone)
	{
		return PhoneNormalizer.Normalize(phone ?? "", PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	// ----- Reading ---------------------------------------------------------------------------------------------

	/// <summary>People in the Contacts list (removed ones are kept in the store but not counted).</summary>
	public int Count()
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = new SqliteCommand("SELECT COUNT(*) FROM contacts WHERE in_list = 1 AND e164 NOT LIKE 'raw:%'", connection);
		return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
	}

	/// <summary>Contacts kept in the store that were removed from the Contacts list.</summary>
	public int RemovedCount()
	{
		return Store.RemovedCount();
	}

	/// <summary>Puts every removed contact back in the Contacts list. Returns how many.</summary>
	public int RestoreRemoved()
	{
		lock (sync)
		{
			return Store.RestoreRemoved();
		}
	}

	/// <summary>Every contact of the Contacts list, in the order they were added.</summary>
	public List<MacContact> All(int limit = int.MaxValue)
	{
		List<MacContact> list = new List<MacContact>();
		using SqliteConnection connection = Open();
		using SqliteCommand command = new SqliteCommand("SELECT rowid, e164, name, city, source, opt_out, tags FROM contacts WHERE in_list = 1 AND e164 NOT LIKE 'raw:%' ORDER BY rowid LIMIT @limit", connection);
		command.Parameters.AddWithValue("@limit", limit);
		using SqliteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new MacContact
			{
				Row = reader.GetInt64(0),
				E164 = reader.GetString(1),
				Name = reader.GetString(2),
				City = reader.GetString(3),
				Source = reader.GetString(4),
				OptedOut = reader.GetInt64(5) != 0,
				Tags = reader.GetString(6)
			});
		}
		return list;
	}

	public MacContact ByRow(long row)
	{
		return All().FirstOrDefault(c => c.Row == row);
	}

	public List<ContactListMember> Members()
	{
		return All().Select(c => new ContactListMember { Phone = c.Phone, Name = c.Name }).ToList();
	}

	// ----- Changing --------------------------------------------------------------------------------------------

	/// <summary>Adds people (new numbers only; a number already saved keeps its saved name). A number that was removed
	/// from the Contacts list earlier is put back in it and counted as added. Returns how many were added.</summary>
	public ContactImportResult Add(IEnumerable<KeyValuePair<string, string>> numbersAndNames, string source, string label, Func<int, string> city = null)
	{
		List<ImportCandidate> candidates = new List<ImportCandidate>();
		int i = 0;
		foreach (KeyValuePair<string, string> item in numbersAndNames ?? Enumerable.Empty<KeyValuePair<string, string>>())
		{
			candidates.Add(new ImportCandidate { Phone = item.Key ?? "", Name = item.Value ?? "", Fields = new ContactFields { City = city?.Invoke(i) ?? "" } });
			i++;
		}
		lock (sync)
		{
			ImportPlan plan = ContactImportPlanner.Plan(candidates, Store.Names(), PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			ContactImportResult result = Store.Commit(plan, null, source, label, "");
			HashSet<string> added = new HashSet<string>(result.AddedContacts.Select(pair => pair.Key), StringComparer.Ordinal);
			List<KeyValuePair<string, string>> back = Reinstate(result.Members.Where(pair => !added.Contains(pair.Key)).ToList());
			result.AddedContacts.AddRange(back);
			return result;
		}
	}

	/// <summary>Puts these people back in the Contacts list when they were removed (in_list = 0). Returns the ones put back.</summary>
	private List<KeyValuePair<string, string>> Reinstate(List<KeyValuePair<string, string>> people)
	{
		List<KeyValuePair<string, string>> back = new List<KeyValuePair<string, string>>();
		if (people.Count == 0)
		{
			return back;
		}
		using SqliteConnection connection = Open();
		using SqliteTransaction transaction = connection.BeginTransaction();
		using SqliteCommand update = new SqliteCommand("UPDATE contacts SET in_list = 1, updated_at = @now WHERE e164 = @e AND in_list = 0", connection, transaction);
		string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
		foreach (KeyValuePair<string, string> person in people)
		{
			update.Parameters.Clear();
			update.Parameters.AddWithValue("@e", person.Key);
			update.Parameters.AddWithValue("@now", now);
			if (update.ExecuteNonQuery() > 0)
			{
				back.Add(person);
			}
		}
		transaction.Commit();
		return back;
	}

	public void Update(long row, string phone, string name)
	{
		string e164 = Normalize(phone);
		if ((phone ?? "").Trim().Length == 0)
		{
			throw new InvalidOperationException(T("Enter a phone number.", "اكتب رقم الجوال."));
		}
		if (e164.Length == 0)
		{
			throw new InvalidOperationException(T("This is not a phone number. Check the digits.", "هذا ليس رقم جوال. تحقق من الأرقام."));
		}
		string clean = ContactImportPlanner.CleanName(name);
		lock (sync)
		{
			using SqliteConnection connection = Open();
			using (SqliteCommand clash = new SqliteCommand("SELECT in_list FROM contacts WHERE e164 = @e AND rowid <> @r", connection))
			{
				clash.Parameters.AddWithValue("@e", e164);
				clash.Parameters.AddWithValue("@r", row);
				object inList = clash.ExecuteScalar();
				if (inList != null && Convert.ToInt64(inList, CultureInfo.InvariantCulture) != 0)
				{
					throw new InvalidOperationException(T("This number is already in your contacts.", "هذا الرقم موجود في جهات الاتصال."));
				}
				if (inList != null)
				{
					// Only a removed copy has this number: the edited contact takes its place (one row per number).
					using SqliteCommand drop = new SqliteCommand("DELETE FROM contacts WHERE e164 = @e AND rowid <> @r AND in_list = 0", connection);
					drop.Parameters.AddWithValue("@e", e164);
					drop.Parameters.AddWithValue("@r", row);
					drop.ExecuteNonQuery();
				}
			}
			using SqliteCommand update = new SqliteCommand("UPDATE contacts SET e164 = @e, phone = @e, name = @n, updated_at = @now WHERE rowid = @r AND in_list = 1", connection);
			update.Parameters.AddWithValue("@e", e164);
			update.Parameters.AddWithValue("@n", clean);
			update.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
			update.Parameters.AddWithValue("@r", row);
			if (update.ExecuteNonQuery() == 0)
			{
				throw new InvalidOperationException(T("That contact is no longer in the list.", "جهة الاتصال هذه لم تعد في القائمة."));
			}
		}
	}

	/// <summary>Takes a contact out of the Contacts list. Its row is kept (in_list = 0), so Restore brings it back.</summary>
	public void Delete(long row)
	{
		lock (sync)
		{
			using SqliteConnection connection = Open();
			using SqliteCommand delete = new SqliteCommand("UPDATE contacts SET in_list = 0, updated_at = @now WHERE rowid = @r AND in_list = 1", connection);
			delete.Parameters.AddWithValue("@r", row);
			delete.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
			if (delete.ExecuteNonQuery() == 0)
			{
				throw new InvalidOperationException(T("That contact is no longer in the list.", "جهة الاتصال هذه لم تعد في القائمة."));
			}
		}
	}

	/// <summary>Empties the Contacts list. Every row is kept (in_list = 0), so Restore brings them all back.</summary>
	public int Clear()
	{
		lock (sync)
		{
			using SqliteConnection connection = Open();
			using SqliteCommand delete = new SqliteCommand("UPDATE contacts SET in_list = 0, updated_at = @now WHERE in_list = 1", connection);
			delete.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
			return delete.ExecuteNonQuery();
		}
	}

	/// <summary>Writes every contact to a CSV file (UTF-8 with BOM so Excel shows Arabic names). Returns the path.</summary>
	public string ExportCsv(string folder)
	{
		Directory.CreateDirectory(folder);
		string path = Path.Combine(folder, "yajes-contacts-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture) + ".csv");
		StringBuilder csv = new StringBuilder("phone,name,city\r\n");
		foreach (MacContact contact in All())
		{
			csv.Append(Csv(contact.Phone)).Append(',').Append(Csv(contact.Name)).Append(',').Append(Csv(contact.City)).Append("\r\n");
		}
		File.WriteAllText(path, csv.ToString(), new UTF8Encoding(true));
		return path;
	}

	private static string Csv(string value)
	{
		string text = value ?? "";
		// A cell that starts like a formula is written as text (CSV injection).
		if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0 && !text.StartsWith("+", StringComparison.Ordinal))
		{
			text = "'" + text;
		}
		return text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
	}

	// ----- Block list ------------------------------------------------------------------------------------------

	public List<string> BlockList()
	{
		try
		{
			return File.Exists(BlockListPath) ? NormalizeBlockList(File.ReadAllLines(BlockListPath)) : new List<string>();
		}
		catch (Exception ex)
		{
			MacLog.Error("blocklist.read", ex);
			return new List<string>();
		}
	}

	public List<string> SaveBlockList(IEnumerable<string> numbers)
	{
		List<string> clean = NormalizeBlockList(numbers);
		MacPaths.WriteAtomic(BlockListPath, string.Join("\n", clean));
		return clean;
	}

	/// <summary>Digits only, no duplicates, in order (Windows YajesForm.BlockList.cs).</summary>
	internal static List<string> NormalizeBlockList(IEnumerable<string> lines)
	{
		List<string> result = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (string line in lines ?? Enumerable.Empty<string>())
		{
			string digits = new string((line ?? "").Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : ' ').Where(char.IsDigit).ToArray());
			if (digits.Length >= 5 && seen.Add(digits))
			{
				result.Add(digits);
			}
		}
		return result;
	}

	/// <summary>Numbers that must not get a message: the block list and contacts marked opted out (E.164 digits).</summary>
	public HashSet<string> DoNotSend()
	{
		HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
		foreach (string number in BlockList())
		{
			string e164 = Normalize(number);
			set.Add(e164.Length > 0 ? e164 : number);
		}
		// Opted-out people stay opted out after they are removed from the list (a smart list or a saved list can still name them).
		using SqliteConnection connection = Open();
		using SqliteCommand command = new SqliteCommand("SELECT e164 FROM contacts WHERE opt_out <> 0 AND e164 NOT LIKE 'raw:%'", connection);
		using SqliteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			set.Add(reader.GetString(0));
		}
		return set;
	}

	// ----- Saved lists -----------------------------------------------------------------------------------------

	public ContactListData Lists()
	{
		lock (sync)
		{
			if (lists != null)
			{
				return lists;
			}
			ContactListData data = null;
			try
			{
				if (File.Exists(ListsPath))
				{
					data = JsonConvert.DeserializeObject<ContactListData>(File.ReadAllText(ListsPath), ListJson);
				}
			}
			catch (Exception ex)
			{
				MacLog.Error("lists.load", ex);
				try
				{
					File.Copy(ListsPath, ListsPath + ".damaged-" + DateTime.Now.ToString("yyyyMMddHHmmss"), overwrite: true);
				}
				catch (Exception)
				{
				}
			}
			data ??= new ContactListData();
			data.Lists = (data.Lists ?? new List<ContactList>()).Where(list => list != null && !string.IsNullOrEmpty(list.Id)).ToList();
			foreach (ContactList list in data.Lists)
			{
				list.Members ??= new List<ContactListMember>();
			}
			data.Last = data.Last != null ? new Dictionary<string, AudienceSelection>(data.Last, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, AudienceSelection>(StringComparer.OrdinalIgnoreCase);
			return lists = data;
		}
	}

	public void SaveLists()
	{
		lock (sync)
		{
			try
			{
				MacPaths.WriteAtomic(ListsPath, JsonConvert.SerializeObject(Lists(), Formatting.None, ListJson));
			}
			catch (Exception ex)
			{
				MacLog.Error("lists.save", ex);
				throw new InvalidOperationException(T("The lists could not be saved. Check that the data folder can be written to.", "تعذر حفظ القوائم. تأكد من إمكانية الكتابة في مجلد البيانات."));
			}
		}
	}

	public string RequireListName(string name, string exceptId)
	{
		string clean = ContactLists.CleanName(name);
		if (clean.Length == 0)
		{
			throw new InvalidOperationException(T("Give the list a name.", "اكتب اسمًا للقائمة."));
		}
		if (ContactLists.NameTaken(Lists(), clean, exceptId))
		{
			throw new InvalidOperationException(T("A list with this name already exists.", "توجد قائمة بهذا الاسم."));
		}
		return clean;
	}

	public ContactList RequireList(string id)
	{
		return ContactLists.Find(Lists(), id) ?? throw new InvalidOperationException(T("That list was deleted.", "تم حذف هذه القائمة."));
	}

	/// <summary>A list people are added to or taken out of by hand (Windows RequireManualList): never a smart list.</summary>
	public ContactList RequireManualList(string id)
	{
		ContactList list = RequireList(id);
		if (list.Rule != null)
		{
			throw new InvalidOperationException(T("This is a smart list: it fills itself from its conditions. Edit the conditions, or save the people as a normal list.", "هذه قائمة ذكية تمتلئ تلقائيًا حسب شروطها. عدّل الشروط، أو احفظ الأشخاص كقائمة عادية."));
		}
		return list;
	}

	// ----- Smart lists (rule lists, Windows 1.0.26 YajesForm.ContactsSync.cs) ---------------------------------------

	private DateTime ruleListsRefreshedAt = DateTime.MinValue;

	public static object RuleToWeb(ContactListRule rule)
	{
		return rule == null ? null : new { city = rule.City, category = rule.Category, source = rule.Source, tag = rule.Tag, addedDays = rule.AddedDays, text = rule.Text };
	}

	/// <summary>Works smart lists out again from the store. Unless forced it runs at most every 20 s. True when one changed.</summary>
	public bool RefreshRuleLists(bool force)
	{
		ContactListData data = Lists();
		List<ContactList> rules;
		lock (sync)
		{
			rules = data.Lists.Where(list => list.Rule != null && !list.Rule.IsEmpty).ToList();
			if (rules.Count == 0 || (!force && DateTime.UtcNow - ruleListsRefreshedAt < TimeSpan.FromSeconds(20)))
			{
				return false;
			}
			ruleListsRefreshedAt = DateTime.UtcNow;
		}
		List<ContactRecord> records;
		try
		{
			records = Store.Records();
		}
		catch (Exception ex)
		{
			MacLog.Error("lists.rules", ex);
			return false;
		}
		DateTime utcNow = DateTime.UtcNow;
		bool changed = false;
		foreach (ContactList list in rules)
		{
			List<ContactListMember> members = ContactRules.Members(records, list.Rule, utcNow);
			if (members.Count != list.Members.Count || !members.Select(member => member.Phone).SequenceEqual(list.Members.Select(member => member.Phone), StringComparer.Ordinal))
			{
				list.Members = members;
				list.Updated = DateTime.Now;
				changed = true;
			}
		}
		if (changed)
		{
			SaveLists();
		}
		return changed;
	}

	/// <summary>List members for these numbers, with the name each one has in the contacts.</summary>
	public List<ContactListMember> MembersFromPhones(IEnumerable<string> phones)
	{
		Dictionary<string, ContactListMember> byKey = new Dictionary<string, ContactListMember>(StringComparer.Ordinal);
		foreach (ContactListMember contact in Members())
		{
			string key = ContactLists.Key(contact.Phone);
			if (key.Length > 0 && !byKey.ContainsKey(key))
			{
				byKey[key] = contact;
			}
		}
		return (phones ?? Enumerable.Empty<string>()).Select(phone => byKey.TryGetValue(ContactLists.Key(phone), out ContactListMember known) ? known : new ContactListMember { Phone = (phone ?? "").Trim(), Name = "" }).ToList();
	}

	/// <summary>The audience picker's data (Windows YajesForm.Audience.cs AudienceState, same names).</summary>
	public object AudienceState()
	{
		RefreshRuleLists(force: false);
		ContactListData data = Lists();
		return new
		{
			lists = data.Lists.Select(list => new
			{
				id = list.Id,
				name = list.Name,
				count = list.Members.Count,
				rule = RuleToWeb(list.Rule),
				phones = list.Members.Select(member => member.Phone).ToList(),
				names = list.Members.Select(member => member.Name ?? "").ToList()
			}).ToList(),
			contacts = Members().Select(contact => new { phone = contact.Phone, name = contact.Name }).ToList(),
			groups = new object[0],
			last = new
			{
				contacts = data.Last.TryGetValue("contacts", out AudienceSelection contacts) ? ContactLists.Clean(contacts, data) : null,
				groups = (AudienceSelection)null
			}
		};
	}
}
