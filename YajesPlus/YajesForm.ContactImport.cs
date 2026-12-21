using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;

namespace YajesPlus;

/// <summary>
/// The contacts import wizard (WebUI/contacts-plus.js): pick a file (Excel, CSV, text, vCard, JSON — read by
/// <see cref="ContactFileReader"/>), see which column the app took for phone, name, city and tags, fix it, see how many
/// rows are valid, invalid, repeated, already in the list or opted out, then import and optionally save the file as a
/// list. The file is read once and kept in memory until the wizard closes. Parsing runs off the window's thread.
/// </summary>
public partial class YajesForm
{
	private static readonly bool contactImportCommandsRegistered = RegisterToolCommands("contact-import.", (form, type, payload) => form.ExecuteContactImportCommand(type, payload));

	private const int ContactImportMaxRows = 100000;

	private ContactFileTable contactImportTable;

	private string contactImportPath;

	private static string ContactImportText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteContactImportCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "contact-import.open":
			return ContactImportOpen();
		case "contact-import.preview":
			return ContactImportPreview(payload);
		case "contact-import.commit":
			return ContactImportCommit(payload);
		case "contact-import.close":
			contactImportTable = null;
			contactImportPath = null;
			return new WebCommandResult { Data = new { ok = true } };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ContactImportOpen()
	{
		string path = PickImportFile("Import contacts from a file", "استيراد جهات الاتصال من ملف");
		if (path == null)
		{
			return new WebCommandResult { Data = new { cancelled = true } };
		}
		List<string> existing = ContactNumbersInGrid();
		List<string> optedOut = ReadBlockList();
		string countryCode = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		return new WebCommandResult
		{
			Async = async delegate
			{
				ContactFileTable table = null;
				ContactImportGuess guess = null;
				ContactFileImportResult counts = null;
				await Task.Run(delegate
				{
					table = ReadImportFile(path);
					guess = ContactFileImporter.Guess(table, countryCode, autoPrefix);
					counts = ContactFileImporter.Import(table, existing, ContactImportMaxRows, countryCode, autoPrefix, guess.Mapping, optedOut);
				});
				if (guess.Rows == 0)
				{
					throw new InvalidOperationException(ImportFileErrorText("empty"));
				}
				contactImportTable = table;
				contactImportPath = path;
				return new
				{
					cancelled = false,
					fileName = Path.GetFileName(path),
					kind = table.Kind,
					truncated = table.Truncated,
					headers = guess.Headers,
					sample = guess.Sample,
					mapping = MappingToWeb(guess.Mapping),
					counts = CountsToWeb(counts)
				};
			}
		};
	}

	private WebCommandResult ContactImportPreview(JObject payload)
	{
		ContactFileTable table = RequireImportTable();
		ContactImportMapping mapping = MappingFromWeb(payload["mapping"] as JObject);
		List<string> existing = ContactNumbersInGrid();
		List<string> optedOut = ReadBlockList();
		string countryCode = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		return new WebCommandResult
		{
			Async = async delegate
			{
				ContactFileImportResult counts = await Task.Run(() => ContactFileImporter.Import(table, existing, ContactImportMaxRows, countryCode, autoPrefix, mapping, optedOut));
				return new { counts = CountsToWeb(counts) };
			}
		};
	}

	private WebCommandResult ContactImportCommit(JObject payload)
	{
		ContactFileTable table = RequireImportTable();
		ContactImportMapping mapping = MappingFromWeb(payload["mapping"] as JObject);
		string listName = (payload.Value<string>("listName") ?? "").Trim();
		ContactListData lists = AudienceData();
		if (listName.Length > 0)
		{
			// Checked before anything is added, so a taken name never leaves a half-done import.
			listName = RequireListName(lists, listName, null);
			if (lists.Lists.Count >= ContactLists.MaxLists)
			{
				throw new InvalidOperationException(AudienceText("You have the most lists allowed. Delete one first.", "وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
			}
		}
		List<string> existing = ContactNumbersInGrid();
		List<string> optedOut = ReadBlockList();
		string countryCode = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		string path = contactImportPath ?? "";
		return new WebCommandResult
		{
			Async = async delegate
			{
				ContactFileImportResult result = await Task.Run(() => ContactFileImporter.Import(table, existing, ContactImportMaxRows, countryCode, autoPrefix, mapping, optedOut));
				// Back on the window's thread: the contacts list is a grid.
				int added = AddImportedContacts(result);
				string listId = "";
				int listCount = 0;
				if (listName.Length > 0 && result.All.Count > 0)
				{
					ContactList list = ContactLists.Create(lists, listName, result.All.Take(ContactLists.MaxMembers).Select(contact => new ContactListMember { Phone = contact.Number, Name = contact.Name }), DateTime.Now);
					SaveAudienceData();
					listId = list.Id;
					listCount = list.Members.Count;
				}
				contactImportTable = null;
				contactImportPath = null;
				RefreshMainScreens();
				return new
				{
					cancelled = false,
					fileName = Path.GetFileName(path),
					count = ContactRowCount(),
					added,
					counts = CountsToWeb(result),
					listId,
					listCount
				};
			},
			After = PushWebState
		};
	}

	private ContactFileTable RequireImportTable()
	{
		return contactImportTable ?? throw new InvalidOperationException(ContactImportText("Choose the file again.", "اختر الملف مرة أخرى."));
	}

	private static object MappingToWeb(ContactImportMapping mapping)
	{
		return new { header = mapping.HasHeader, phone = mapping.Phone, name = mapping.Name, city = mapping.City, tags = mapping.Tags };
	}

	private static ContactImportMapping MappingFromWeb(JObject value)
	{
		if (value == null)
		{
			throw new InvalidOperationException(ContactImportText("Choose the phone column.", "اختر عمود الجوال."));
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
}
