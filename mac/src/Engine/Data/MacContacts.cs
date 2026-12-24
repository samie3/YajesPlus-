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

	public bool OptedOut { get; set; }

	public string Phone => "+" + E164;
}

/// <summary>
/// 1.0.25: the Mac's contacts. One central database (contacts.db, the Windows schema and code: ContactStore.cs, linked),
/// one row per person keyed by the E.164 number, so 0501234567, +966 50 123 4567 and 00966501234567 are one contact.
/// Every way in (paste, file import, the Send page) goes through ContactImportPlanner + ContactStore.Commit, so dedup and
/// the import history are the same as on Windows. Saved lists are contact-lists.json (ContactLists.cs, linked), the block
/// list is blocklist.txt (one number per line, as on Windows).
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

	public int Count()
	{
		return Store.Count();
	}

	/// <summary>Every contact, in the order they were added.</summary>
	public List<MacContact> All(int limit = int.MaxValue)
	{
		List<MacContact> list = new List<MacContact>();
		using SqliteConnection connection = Open();
		using SqliteCommand command = new SqliteCommand("SELECT rowid, e164, name, city, source, opt_out FROM contacts ORDER BY rowid LIMIT @limit", connection);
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
				OptedOut = reader.GetInt64(5) != 0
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

	/// <summary>Adds people (new numbers only; a number already saved keeps its saved name). Returns how many were new.</summary>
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
			return Store.Commit(plan, null, source, label, "");
		}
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
			using (SqliteCommand clash = new SqliteCommand("SELECT rowid FROM contacts WHERE e164 = @e AND rowid <> @r", connection))
			{
				clash.Parameters.AddWithValue("@e", e164);
				clash.Parameters.AddWithValue("@r", row);
				if (clash.ExecuteScalar() != null)
				{
					throw new InvalidOperationException(T("This number is already in your contacts.", "هذا الرقم موجود في جهات الاتصال."));
				}
			}
			using SqliteCommand update = new SqliteCommand("UPDATE contacts SET e164 = @e, name = @n, updated_at = @now WHERE rowid = @r", connection);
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

	public void Delete(long row)
	{
		lock (sync)
		{
			using SqliteConnection connection = Open();
			using SqliteCommand delete = new SqliteCommand("DELETE FROM contacts WHERE rowid = @r", connection);
			delete.Parameters.AddWithValue("@r", row);
			if (delete.ExecuteNonQuery() == 0)
			{
				throw new InvalidOperationException(T("That contact is no longer in the list.", "جهة الاتصال هذه لم تعد في القائمة."));
			}
		}
	}

	public int Clear()
	{
		lock (sync)
		{
			using SqliteConnection connection = Open();
			using SqliteCommand delete = new SqliteCommand("DELETE FROM contacts", connection);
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
		foreach (MacContact contact in All().Where(c => c.OptedOut))
		{
			set.Add(contact.E164);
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
		ContactListData data = Lists();
		return new
		{
			lists = data.Lists.Select(list => new
			{
				id = list.Id,
				name = list.Name,
				count = list.Members.Count,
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
