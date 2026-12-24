using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;
using YajesPlus.Mac.Data;
using YajesPlus.Mac.Sending;

namespace YajesPlus.Mac.Bridge;

/// <summary>1.0.25: Contacts on the Mac (Windows YajesForm.WebBridge.cs contacts commands, YajesForm.Audience.cs,
/// YajesForm.ContactImport.cs, YajesForm.SavedViews.cs contacts-view, YajesForm.BlockList.cs), on the central contacts
/// database (one person per E.164 number).
/// 1.0.28 (parity with Windows 1.0.26/1.0.27): smart lists (audience.rule-facets / rule-preview / rule-save), removed
/// contacts kept and restorable (contacts-store.state / contacts-store.restore).</summary>
public sealed partial class Router
{
	private const int ContactImportMaxRows = 100000;

	private static readonly string[] ImportExtensions = { "xlsx", "xls", "csv", "txt", "vcf", "json", "tsv" };

	private ContactFileTable contactImportTable;

	private string contactImportPath;

	private int SafeCount()
	{
		try
		{
			return ContactBook.Count();
		}
		catch (Exception ex)
		{
			MacLog.Error("contacts.count", ex);
			return 0;
		}
	}

	/// <summary>The first 2000 contacts for the pages' state (Windows ReadContactsForWeb: phone, name, rowIndex).</summary>
	private List<object> StateContacts()
	{
		try
		{
			return ContactBook.All(2000).Select(c => (object)new { phone = c.Phone, name = c.Name, rowIndex = c.Row }).ToList();
		}
		catch (Exception ex)
		{
			MacLog.Error("contacts.state", ex);
			return new List<object>();
		}
	}

	private void ContactsChanged()
	{
		_ = Task.Delay(50).ContinueWith(_ => PushState());
	}

	private async Task<object> ContactCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "audience.state":
			return ContactBook.AudienceState();
		case "audience.list-create":
		{
			string name = ContactBook.RequireListName(payload.Value<string>("name"), null);
			RequireRoomForList();
			ContactList list = ContactLists.Create(ContactBook.Lists(), name, ContactBook.MembersFromPhones(PayloadPhones(payload)), DateTime.Now);
			ContactBook.SaveLists();
			return new { id = list.Id, count = list.Members.Count, state = ContactBook.AudienceState() };
		}
		case "audience.list-from-text":
			return await Task.Run(() => ListFromText(payload));
		case "audience.rule-facets":
			return await Task.Run(RuleFacets);
		case "audience.rule-preview":
			return await Task.Run(() => RulePreview(payload));
		case "audience.rule-save":
			return await Task.Run(() => RuleSave(payload));
		case "contacts-store.state":
			return await Task.Run(ContactsStoreState);
		case "contacts-store.restore":
			return await Task.Run(ContactsStoreRestore);
		case "audience.list-add":
		{
			ContactList list = ContactBook.RequireManualList(payload.Value<string>("id"));
			int added = ContactLists.AddMembers(list, ContactBook.MembersFromPhones(PayloadPhones(payload)), DateTime.Now);
			ContactBook.SaveLists();
			return new { added, count = list.Members.Count, state = ContactBook.AudienceState() };
		}
		case "audience.list-remove":
		{
			ContactList list = ContactBook.RequireManualList(payload.Value<string>("id"));
			int removed = ContactLists.RemoveMembers(list, PayloadPhones(payload), DateTime.Now);
			ContactBook.SaveLists();
			return new { removed, count = list.Members.Count, state = ContactBook.AudienceState() };
		}
		case "audience.list-rename":
		{
			ContactList list = ContactBook.RequireList(payload.Value<string>("id"));
			list.Name = ContactBook.RequireListName(payload.Value<string>("name"), list.Id);
			list.Updated = DateTime.Now;
			ContactBook.SaveLists();
			return new { state = ContactBook.AudienceState() };
		}
		case "audience.list-delete":
		{
			ContactListData data = ContactBook.Lists();
			ContactList list = ContactBook.RequireList(payload.Value<string>("id"));
			data.Lists.Remove(list);
			foreach (string kind in data.Last.Keys.ToList())
			{
				data.Last[kind] = ContactLists.Clean(data.Last[kind], data);
			}
			ContactBook.SaveLists();
			return new { state = ContactBook.AudienceState() };
		}
		case "audience.last-save":
		{
			string kind = payload.Value<string>("kind") == "groups" ? "groups" : "contacts";
			AudienceSelection selection = null;
			try
			{
				selection = (payload["selection"] as JObject)?.ToObject<AudienceSelection>(JsonSerializer.Create(SelectionJson));
			}
			catch (Exception)
			{
			}
			ContactListData data = ContactBook.Lists();
			data.Last[kind] = ContactLists.Clean(selection, data);
			ContactBook.SaveLists();
			return new { ok = true };
		}
		case "contacts-view.rows":
			return await Task.Run(ContactsViewRows);
		case "contact-update":
			ContactBook.Update(payload.Value<long?>("rowIndex") ?? -1, payload.Value<string>("phone"), payload.Value<string>("name"));
			ContactsChanged();
			return new { ok = true, count = SafeCount() };
		case "contact-delete":
			ContactBook.Delete(payload.Value<long?>("rowIndex") ?? -1);
			ContactsChanged();
			return new { ok = true, count = SafeCount() };
		case "clear-contacts":
			ContactBook.Clear();
			ContactsChanged();
			return new { count = 0 };
		case "paste-contacts":
			return await Task.Run(() => PasteContacts(payload.Value<string>("text") ?? ""));
		case "import-contacts":
			return await ImportContactsFile();
		case "export-contacts":
			return await Task.Run(ExportContacts);
		case "contact-import.open":
			return await ContactImportOpen();
		case "contact-import.preview":
		{
			ContactFileTable table = RequireImportTable();
			ContactImportMapping mapping = MappingFromWeb(payload["mapping"] as JObject);
			ContactFileImportResult counts = await Task.Run(() => ContactFileImporter.Import(table, ExistingNumbers(), ContactImportMaxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix, mapping, ContactBook.BlockList()));
			return new { counts = CountsToWeb(counts) };
		}
		case "contact-import.commit":
			return await Task.Run(() => ContactImportCommit(payload));
		case "contact-import.close":
			contactImportTable = null;
			contactImportPath = null;
			return new { ok = true };
		case "blocklist.get":
		{
			List<string> numbers = ContactBook.BlockList();
			return new { numbers, count = numbers.Count };
		}
		case "blocklist.save":
		{
			List<string> numbers = ContactBook.SaveBlockList((payload["numbers"] as JArray)?.Select(token => Convert.ToString(token)) ?? Enumerable.Empty<string>());
			return new { numbers };
		}
		default:
			return null;
		}
	}

	private void RequireRoomForList()
	{
		if (ContactBook.Lists().Lists.Count >= ContactLists.MaxLists)
		{
			throw new InvalidOperationException(T("You have the most lists allowed. Delete one first.", "وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
		}
	}

	private static List<string> PayloadPhones(JObject payload)
	{
		return payload["phones"] is JArray array ? array.Select(item => Convert.ToString(item) ?? "").Where(item => item.Trim().Length > 0).ToList() : new List<string>();
	}

	private List<string> ExistingNumbers()
	{
		return ContactBook.All().Select(c => c.E164).ToList();
	}

	/// <summary>Paste: new numbers are added to the contacts (one person per number) and saved as a list.</summary>
	private object ListFromText(JObject payload)
	{
		string name = ContactBook.RequireListName(payload.Value<string>("name"), null);
		RequireRoomForList();
		ContactParseResult parsed = ContactTextParser.Parse(payload.Value<string>("text") ?? "", null, ContactLists.MaxMembers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		if (parsed.Contacts.Count == 0)
		{
			throw new InvalidOperationException(T("No phone numbers found in that text.", "لم يتم العثور على أرقام في هذا النص."));
		}
		ContactImportResult added = ContactBook.Add(parsed.Contacts.Select(c => new KeyValuePair<string, string>(c.Number, c.Name)), "paste", T("Pasted list", "قائمة ملصقة"));
		ContactList list = ContactLists.Create(ContactBook.Lists(), name, parsed.Contacts.Select(c => new ContactListMember { Phone = "+" + c.Number.TrimStart('+'), Name = c.Name }), DateTime.Now);
		ContactBook.SaveLists();
		ContactsChanged();
		return new { id = list.Id, count = list.Members.Count, addedToContacts = added.AddedContacts.Count, invalid = parsed.Invalid, duplicates = parsed.Duplicates, state = ContactBook.AudienceState() };
	}

	private object PasteContacts(string text)
	{
		ContactParseResult parsed = ContactTextParser.Parse(text, ExistingNumbers(), ContactImportMaxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		ContactImportResult result = ContactBook.Add(parsed.Contacts.Select(c => new KeyValuePair<string, string>(c.Number, c.Name)), "paste", T("Pasted numbers", "أرقام ملصقة"));
		ContactsChanged();
		return new
		{
			added = result.AddedContacts.Count,
			duplicates = parsed.Duplicates,
			existing = parsed.Existing + Math.Max(0, parsed.Contacts.Count - result.AddedContacts.Count),
			invalid = parsed.Invalid,
			overLimit = parsed.OverLimit,
			count = SafeCount()
		};
	}

	private async Task<object> ImportContactsFile()
	{
		string path = await host.PickFileAsync(T("Choose a file with contacts", "اختر ملفًا فيه جهات الاتصال"), ImportExtensions);
		if (string.IsNullOrEmpty(path))
		{
			return new { cancelled = true };
		}
		return await Task.Run(() =>
		{
			ContactFileTable table = ReadImportFile(path);
			ContactFileImportResult result = ContactFileImporter.Import(table, ExistingNumbers(), ContactImportMaxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			ContactImportResult added = ContactBook.Add(result.Contacts.Select(c => new KeyValuePair<string, string>(c.Number, c.Name)), "file", Path.GetFileName(path));
			ContactsChanged();
			return (object)new
			{
				cancelled = false,
				fileName = Path.GetFileName(path),
				count = SafeCount(),
				added = added.AddedContacts.Count,
				duplicates = result.Duplicates,
				invalid = result.Invalid,
				existing = result.Existing,
				overLimit = result.OverLimit
			};
		});
	}

	private object ExportContacts()
	{
		if (SafeCount() == 0)
		{
			throw new InvalidOperationException(T("Add contacts before exporting.", "أضف جهات اتصال قبل التصدير."));
		}
		string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
		string folder = Directory.Exists(downloads) ? downloads : MacPaths.Sub("exports");
		string path = ContactBook.ExportCsv(folder);
		try
		{
			host.OpenFolder(folder);
		}
		catch (Exception ex)
		{
			MacLog.Error("contacts.export.open", ex);
		}
		return new { cancelled = false, path };
	}

	/// <summary>Every contact as a compact row [rowIndex, number, name, city, tags, messaged 0/1] (Windows ContactsViewRows).</summary>
	private object ContactsViewRows()
	{
		List<MacContact> all = ContactBook.All();
		DateTime now = DateTime.UtcNow;
		List<object[]> rows = all.Select(c => new object[] { c.Row, c.Phone, c.Name, c.City, c.Tags, SentHistory.Shared.SentWithin(c.E164, 36500, now) ? 1 : 0 }).ToList();
		ContactBook.RefreshRuleLists(force: false);
		ContactListData data = ContactBook.Lists();
		return new
		{
			total = rows.Count,
			hasCity = all.Any(c => c.City.Length > 0),
			hasTags = all.Any(c => c.Tags.Length > 0),
			rows,
			lists = data.Lists.Select(list => new { id = list.Id, name = list.Name, keys = list.Members.Select(member => ContactLists.Key(member.Phone)).ToList() }).ToList()
		};
	}

	// ----- Import wizard (contacts-plus.js) -----------------------------------------------------------------------

	private static ContactFileTable ReadImportFile(string path)
	{
		try
		{
			return ContactFileReader.Read(path);
		}
		catch (ContactFileException exception)
		{
			throw new InvalidOperationException(ImportFileErrorText(exception.Code));
		}
		catch (IOException)
		{
			throw new InvalidOperationException(T("The file could not be opened. Close it in Excel or Numbers and try again.", "تعذر فتح الملف. أغلقه في Excel أو Numbers ثم حاول مرة أخرى."));
		}
		catch (UnauthorizedAccessException)
		{
			throw new InvalidOperationException(T("Yajes Plus is not allowed to open that file. Copy it to Documents and try again.", "لا يُسمح لـ Yajes Plus بفتح هذا الملف. انسخه إلى المستندات ثم حاول مرة أخرى."));
		}
	}

	private static string ImportFileErrorText(string code)
	{
		switch (code)
		{
		case "notFound":
			return T("The file was not found.", "لم يتم العثور على الملف.");
		case "empty":
			return T("The file is empty.", "الملف فارغ.");
		case "tooLarge":
			return T("The file is too large (60 MB maximum).", "الملف كبير جدًا (الحد الأقصى 60 ميغابايت).");
		case "protected":
			return T("This Excel file is password protected. Remove the password in Excel and try again.", "ملف Excel هذا محمي بكلمة مرور. أزل كلمة المرور في Excel ثم حاول مرة أخرى.");
		case "damaged":
			return T("The file could not be read. It may be damaged or password protected.", "تعذرت قراءة الملف. قد يكون تالفًا أو محميًا بكلمة مرور.");
		default:
			// No "JSON" in the words: the shared plain error helper treats that word as technical text (app.js TECHNICAL_ERROR).
			return T("This file type is not supported. Use an Excel, CSV, text or vCard (.vcf) file.", "نوع الملف غير مدعوم. استخدم ملف Excel أو CSV أو ملفًا نصيًا أو vCard (.vcf).");
		}
	}

	private async Task<object> ContactImportOpen()
	{
		string path = await host.PickFileAsync(T("Import contacts from a file", "استيراد جهات الاتصال من ملف"), ImportExtensions);
		if (string.IsNullOrEmpty(path))
		{
			return new { cancelled = true };
		}
		return await Task.Run(() =>
		{
			ContactFileTable table = ReadImportFile(path);
			ContactImportGuess guess = ContactFileImporter.Guess(table, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			if (guess.Rows == 0)
			{
				throw new InvalidOperationException(ImportFileErrorText("empty"));
			}
			ContactFileImportResult counts = ContactFileImporter.Import(table, ExistingNumbers(), ContactImportMaxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix, guess.Mapping, ContactBook.BlockList());
			contactImportTable = table;
			contactImportPath = path;
			return (object)new
			{
				cancelled = false,
				fileName = Path.GetFileName(path),
				kind = table.Kind,
				truncated = table.Truncated,
				headers = guess.Headers,
				sample = guess.Sample,
				mapping = new { header = guess.Mapping.HasHeader, phone = guess.Mapping.Phone, name = guess.Mapping.Name, city = guess.Mapping.City, tags = guess.Mapping.Tags },
				counts = CountsToWeb(counts)
			};
		});
	}

	private object ContactImportCommit(JObject payload)
	{
		ContactFileTable table = RequireImportTable();
		ContactImportMapping mapping = MappingFromWeb(payload["mapping"] as JObject);
		string listName = (payload.Value<string>("listName") ?? "").Trim();
		if (listName.Length > 0)
		{
			// Checked before anything is added, so a taken name never leaves a half-done import.
			listName = ContactBook.RequireListName(listName, null);
			RequireRoomForList();
		}
		ContactFileImportResult result = ContactFileImporter.Import(table, ExistingNumbers(), ContactImportMaxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix, mapping, ContactBook.BlockList());
		int cityIndex = -1;
		if (mapping.City >= 0 && result.ExtraHeaders != null)
		{
			// The city column is kept next to the number (ExtraHeaders follow the file's columns).
			cityIndex = Array.FindIndex(result.ExtraHeaders, header => ContactFileImporter.IsCityHeader(header));
		}
		List<ImportedContact> contacts = result.Contacts;
		ContactImportResult added = ContactBook.Add(contacts.Select(c => new KeyValuePair<string, string>(c.Number, c.Name)), "file", Path.GetFileName(contactImportPath ?? ""),
			i => cityIndex >= 0 && contacts[i].Extra != null && cityIndex < contacts[i].Extra.Length ? contacts[i].Extra[cityIndex] : "");
		string listId = "";
		int listCount = 0;
		if (listName.Length > 0 && result.All.Count > 0)
		{
			ContactList list = ContactLists.Create(ContactBook.Lists(), listName, result.All.Take(ContactLists.MaxMembers).Select(c => new ContactListMember { Phone = "+" + c.Number.TrimStart('+'), Name = c.Name }), DateTime.Now);
			ContactBook.SaveLists();
			listId = list.Id;
			listCount = list.Members.Count;
		}
		string fileName = Path.GetFileName(contactImportPath ?? "");
		contactImportTable = null;
		contactImportPath = null;
		ContactsChanged();
		return new { cancelled = false, fileName, count = SafeCount(), added = added.AddedContacts.Count, counts = CountsToWeb(result), listId, listCount };
	}

	private ContactFileTable RequireImportTable()
	{
		return contactImportTable ?? throw new InvalidOperationException(T("Choose the file again.", "اختر الملف مرة أخرى."));
	}

	private static ContactImportMapping MappingFromWeb(JObject value)
	{
		if (value == null)
		{
			throw new InvalidOperationException(T("Choose the phone column.", "اختر عمود الجوال."));
		}
		return new ContactImportMapping
		{
			HasHeader = value.Value<bool?>("header") ?? false,
			Phone = value.Value<int?>("phone") ?? -1,
			Name = value.Value<int?>("name") ?? -1,
			City = value.Value<int?>("city") ?? -1,
			Tags = value.Value<int?>("tags") ?? -1
		};
	}

	private static object CountsToWeb(ContactFileImportResult result)
	{
		return new
		{
			rows = result.Rows,
			valid = result.Contacts.Count,
			existing = result.Existing,
			invalid = result.Invalid,
			duplicates = result.Duplicates,
			optedOut = result.OptedOut,
			overLimit = result.OverLimit,
			list = result.All.Count
		};
	}

	// ----- Smart lists (Windows YajesForm.ContactsSync.cs, audience.rule-*) ----------------------------------------

	private static ContactListRule ParseRule(JObject value)
	{
		value ??= new JObject();
		int days = 0;
		try
		{
			days = value.Value<int?>("addedDays") ?? 0;
		}
		catch (Exception)
		{
			days = 0;
		}
		return new ContactListRule
		{
			City = value.Value<string>("city") ?? "",
			Category = value.Value<string>("category") ?? "",
			Source = value.Value<string>("source") ?? "",
			Tag = value.Value<string>("tag") ?? "",
			AddedDays = days,
			Text = value.Value<string>("text") ?? ""
		};
	}

	private static ContactListRule CleanRule(JObject payload)
	{
		return ContactRules.Clean(ParseRule(payload["rule"] as JObject), T);
	}

	/// <summary>Filter suggestions of the smart list dialog: the cities, categories, sources and tags the contacts have.</summary>
	private object RuleFacets()
	{
		List<ContactRecord> records = ContactBook.Store.Records();
		Func<List<ContactFacet>, object> web = list => list.Select(item => new { value = item.Value, count = item.Count }).ToList();
		return new
		{
			total = records.Count(record => !record.OptOut),
			cities = web(ContactRules.Facet(records, record => new[] { record.City })),
			categories = web(ContactRules.Facet(records, record => new[] { record.Category })),
			sources = web(ContactRules.Facet(records, record => new[] { record.Source })),
			tags = web(ContactRules.Facet(records, record => ContactRules.SplitTags(record.Tags)))
		};
	}

	/// <summary>How many people match the conditions now, and the first few of them.</summary>
	private object RulePreview(JObject payload)
	{
		ContactListRule rule = CleanRule(payload);
		List<ContactListMember> members = ContactRules.Members(ContactBook.Store.Records(), rule, DateTime.UtcNow);
		return new { count = members.Count, sample = members.Take(6).Select(member => new { phone = member.Phone, name = member.Name }).ToList() };
	}

	/// <summary>Saves a smart list (new, or the conditions / name of an existing one) with the people who match now.</summary>
	private object RuleSave(JObject payload)
	{
		ContactListRule rule = CleanRule(payload);
		string id = payload.Value<string>("id") ?? "";
		ContactList list = id.Length > 0 ? ContactBook.RequireList(id) : null;
		string name = ContactBook.RequireListName(payload.Value<string>("name"), list?.Id);
		List<ContactListMember> members = ContactRules.Members(ContactBook.Store.Records(), rule, DateTime.UtcNow);
		if (list == null)
		{
			RequireRoomForList();
			list = ContactLists.Create(ContactBook.Lists(), name, new List<ContactListMember>(), DateTime.Now);
		}
		list.Name = name;
		list.Rule = rule;
		list.Members = members;
		list.Updated = DateTime.Now;
		ContactBook.SaveLists();
		ContactsChanged();
		return new { id = list.Id, count = members.Count, state = ContactBook.AudienceState() };
	}

	// ----- Removed contacts (Windows YajesForm.ContactsSync.cs, contacts-store.*) ----------------------------------

	/// <summary>The status line under the Contacts table: saved, and how many removed contacts can be restored. On the Mac
	/// the list is the database itself, so it is always saved.</summary>
	private object ContactsStoreState()
	{
		int inList = SafeCount();
		int removed = 0;
		string error = "";
		try
		{
			removed = ContactBook.RemovedCount();
		}
		catch (Exception ex)
		{
			MacLog.Error("contacts.removed", ex);
			error = T("Your contacts could not be read. Restart Yajes Plus; if it keeps happening, contact support.", "تعذرت قراءة جهات الاتصال. أعد تشغيل ياجس بلس، وإذا تكرر ذلك تواصل مع الدعم.");
		}
		return new { saving = error.Length == 0, contacts = inList + removed, inList, removed, savedAt = "", error };
	}

	/// <summary>Puts every removed contact back in the Contacts list.</summary>
	private object ContactsStoreRestore()
	{
		int restored = ContactBook.RestoreRemoved();
		if (restored > 0)
		{
			ContactBook.RefreshRuleLists(force: true);
			ContactsChanged();
		}
		return new { restored, added = restored, count = SafeCount() };
	}
}
