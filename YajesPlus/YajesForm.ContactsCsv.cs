using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using YajesPlus.Contacts;
using YajesPlus.GoogleContacts;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

public partial class YajesForm
{
	private readonly List<ContactCsvRow> contactsFileRows = new List<ContactCsvRow>();

	private string contactsFilePath = "";

	private string contactsFileSource = "";

	private int contactsFileSkipped;

	private bool contactsFileTruncated;

	private static string ContactsFileText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteContactsFileCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "contacts-file-state":
			return new WebCommandResult { Data = ContactsFileSnapshot() };
		case "contacts-file-pick":
		{
			string picked = PickImportFile("Choose a contacts file", "اختر ملف جهات اتصال");
			if (picked == null)
			{
				return new WebCommandResult { Data = new { cancelled = true } };
			}
			return new WebCommandResult { Data = LoadContactsFile(picked) };
		}
		case "contacts-file-load":
		{
			string path = payload.Value<string>("path") ?? "";
			if (!File.Exists(path))
			{
				throw new InvalidOperationException(ContactsFileText("Choose an existing file.", "اختر ملفًا موجودًا."));
			}
			return new WebCommandResult { Data = LoadContactsFile(path) };
		}
		case "contacts-file-paste":
		{
			string text = payload.Value<string>("text") ?? "";
			int room = Math.Max(0, ContactsCsvService.MaxRows - contactsFileRows.Count);
			ContactParseResult parsed = ContactTextParser.Parse(text, contactsFileRows.Select(row => row.Number), room);
			foreach (ParsedContact contact in parsed.Contacts)
			{
				contactsFileRows.Add(new ContactCsvRow { Number = contact.Number, Name = contact.Name });
			}
			if (parsed.Contacts.Count > 0 && string.IsNullOrWhiteSpace(contactsFilePath))
			{
				contactsFileSource = "paste";
			}
			if (contactsFileRows.Count >= ContactsCsvService.MaxRows)
			{
				contactsFileTruncated = true;
			}
			return new WebCommandResult
			{
				Data = new
				{
					added = parsed.Contacts.Count,
					duplicates = parsed.Duplicates,
					existing = parsed.Existing,
					invalid = parsed.Invalid,
					full = parsed.OverLimit,
					snapshot = ContactsFileSnapshot()
				}
			};
		}
		case "contacts-file-generate":
		{
			if (contactsFileRows.Count == 0)
			{
				throw new InvalidOperationException(ContactsFileText("Load an Excel file before generating names.", "حمّل ملف Excel قبل توليد الأسماء."));
			}
			string prefix = payload.Value<string>("prefix") ?? ContactsFileText("TEMP Contact", "جهة");
			string suffix = payload.Value<string>("suffix") ?? "";
			int increment = Math.Max(1, Math.Min(100000, payload.Value<int?>("increment") ?? 1));
			int generated = ContactsCsvService.GenerateNames(contactsFileRows, prefix, increment, suffix);
			object snapshot = ContactsFileSnapshot();
			return new WebCommandResult { Data = new { generated, snapshot } };
		}
		case "contacts-file-rename":
		{
			int index = payload.Value<int?>("index") ?? -1;
			if (index < 0 || index >= contactsFileRows.Count)
			{
				throw new InvalidOperationException(ContactsFileText("That contact is no longer in the list.", "هذه الجهة لم تعد في القائمة."));
			}
			string name = (payload.Value<string>("name") ?? "").Trim();
			if (name.Length > 120)
			{
				name = name.Substring(0, 120);
			}
			contactsFileRows[index].Name = name;
			return new WebCommandResult { Data = ContactsFileSnapshot() };
		}
		case "contacts-file-export":
		{
			if (contactsFileRows.Count == 0)
			{
				throw new InvalidOperationException(ContactsFileText("Load an Excel file before exporting.", "حمّل ملف Excel قبل التصدير."));
			}
			string path = payload.Value<string>("path") ?? "";
			if (string.IsNullOrWhiteSpace(path))
			{
				using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
				{
					Title = ContactsFileText("Export Google Contacts CSV", "تصدير ملف جهات Google"),
					Filter = ContactsFileText("CSV file (*.csv)|*.csv", "ملف CSV (*.csv)|*.csv"),
					FileName = ContactsFileText("Yajes Export ", "تصدير ياجز ") + DateTime.Now.ToString("yyyy-MM-dd") + ".csv",
					DefaultExt = "csv",
					AddExtension = true,
					OverwritePrompt = true
				});
				dialog.InitialDirectory = ContactsFileExportFolder();
				if (dialog.ShowDialog(this) != DialogResult.OK)
				{
					return new WebCommandResult { Data = new { cancelled = true, path = "" } };
				}
				path = dialog.FileName;
			}
			if (!path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
			{
				path += ".csv";
			}
			string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
			if (!ContactsFileInside(path, documents) && !ContactsFileInside(path, ContactsFileExportFolder()))
			{
				throw new InvalidOperationException(ContactsFileText("Choose a location inside Documents or the Yajes Plus export folder.", "اختر مكانًا داخل المستندات أو مجلد تصدير ياجز."));
			}
			int skipped;
			int exported = ContactsCsvService.Export(path, contactsFileRows, out skipped);
			return new WebCommandResult { Data = new { path, exported, skipped } };
		}
		case "contacts-file-clear":
			contactsFileRows.Clear();
			contactsFilePath = "";
			contactsFileSource = "";
			contactsFileSkipped = 0;
			contactsFileTruncated = false;
			return new WebCommandResult { Data = ContactsFileSnapshot() };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object LoadContactsFile(string path)
	{
		// Any file type (YajesForm.FileImport.cs): phone column found, numbers normalised, repeats dropped.
		ContactFileImportResult import = ImportContactsFromFile(path, null, ContactsCsvService.MaxRows);
		if (import.Contacts.Count == 0)
		{
			throw new InvalidOperationException(ContactsFileText("No phone numbers were found in that file.", "لم يتم العثور على أرقام هواتف في هذا الملف."));
		}
		contactsFileRows.Clear();
		contactsFileRows.AddRange(import.Contacts.Select(contact => new ContactCsvRow { Number = contact.Number, Name = contact.Name }));
		contactsFilePath = Path.GetFullPath(path);
		contactsFileSource = "file";
		contactsFileSkipped = import.Invalid + import.Duplicates;
		contactsFileTruncated = import.Truncated || import.OverLimit > 0;
		return ContactsFileSnapshot();
	}

	private object ContactsFileSnapshot()
	{
		return new
		{
			fileName = string.IsNullOrWhiteSpace(contactsFilePath) ? "" : Path.GetFileName(contactsFilePath),
			filePath = contactsFilePath,
			source = contactsFileSource,
			skipped = contactsFileSkipped,
			truncated = contactsFileTruncated,
			rows = contactsFileRows.Select(row => new { number = row.Number, name = row.Name }).ToList()
		};
	}

	private static bool ContactsFileInside(string path, string folder)
	{
		try
		{
			string fullPath = Path.GetFullPath(path);
			string fullFolder = Path.GetFullPath(folder);
			if (!fullFolder.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
			{
				fullFolder += Path.DirectorySeparatorChar;
			}
			if (!fullPath.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			for (string directory = Path.GetDirectoryName(fullPath); !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
			{
				if (!(directory + Path.DirectorySeparatorChar).StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase))
				{
					break;
				}
				if (Directory.Exists(directory) && (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
				{
					return false;
				}
			}
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static string ContactsFileExportFolder()
	{
		string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Yajes Plus", "Exports");
		Directory.CreateDirectory(folder);
		return folder;
	}
}
