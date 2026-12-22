using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;

namespace YajesPlus;

/// <summary>
/// Shared "paste numbers" commands for every paste box in the app: numbers.parse previews what a paste will add
/// (same parser the add commands use, run off the UI thread), numbers.clipboard reads the clipboard so a paste box
/// can open already filled.
/// </summary>
public partial class YajesForm
{
	private const int NumbersPreviewRows = 60;

	private const int NumbersClipboardLimit = 2000000;

	private static readonly bool numbersCommandsRegistered = RegisterToolCommands("numbers.", (form, type, payload) => form.ExecuteNumbersCommand(type, payload));

	// WhatsApp ids pasted into tools that accept them (add members, number checker), e.g. 123456789012345@lid.
	private static readonly Regex WhatsAppIdPattern = new Regex(@"(?<![\w@])[0-9\u0660-\u0669\u06F0-\u06F9]{5,25}@(lid|uid|c\.us|s\.whatsapp\.net)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private WebCommandResult ExecuteNumbersCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "numbers.parse":
			return NumbersParse(payload ?? new JObject());
		case "numbers.clipboard":
			return new WebCommandResult { Data = new { text = NumbersClipboardText() } };
		case "numbers.file":
			return NumbersFromFile();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult NumbersParse(JObject payload)
	{
		string text = payload.Value<string>("text") ?? "";
		string target = payload.Value<string>("target") ?? "";
		List<string> existing = NumbersExistingFor(target);
		bool acceptsIds = target == "add-members" || target == "number-checker";
		string country = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		return new WebCommandResult
		{
			Async = () => Task.Run<object>(() =>
			{
				List<string> ids = acceptsIds ? NumbersTakeWhatsAppIds(ref text) : new List<string>();
				ContactParseResult parsed = ContactTextParser.Parse(text, existing, int.MaxValue, country, autoPrefix);
				HashSet<string> known = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
				HashSet<string> idSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				int idCount = 0;
				foreach (string id in ids)
				{
					if (known.Contains(id))
					{
						parsed.Existing++;
					}
					else if (!idSeen.Add(id))
					{
						parsed.Duplicates++;
					}
					else
					{
						idCount++;
					}
				}
				return new
				{
					count = parsed.Contacts.Count + idCount,
					duplicates = parsed.Duplicates,
					existing = parsed.Existing,
					invalid = parsed.Invalid,
					named = parsed.Contacts.Count(contact => contact.Name.Length > 0),
					// 1.0.19: kind = mobile / landline / service / invalid / "" (unknown), a label only (PhoneNormalizer.Classify).
					numbers = parsed.Contacts.Take(NumbersPreviewRows).Select(contact => new { number = contact.Number, name = contact.Name, kind = PhoneNormalizer.KindName(PhoneNormalizer.Classify(contact.Number)) })
						.Concat(idSeen.Take(Math.Max(0, NumbersPreviewRows - parsed.Contacts.Count)).Select(id => new { number = id, name = "", kind = "" }))
						.ToList()
				};
			})
		};
	}

	/// <summary>Numbers already in the list a paste box adds to, so the preview can say how many are already there.</summary>
	private List<string> NumbersExistingFor(string target)
	{
		List<string> numbers = new List<string>();
		switch (target)
		{
		case "contacts":
			foreach (DataGridViewRow row in gridTargets.Rows)
			{
				if (!row.IsNewRow)
				{
					numbers.Add(Convert.ToString(row.Cells[0].Value) ?? "");
				}
			}
			break;
		case "contacts-file":
			numbers.AddRange(contactsFileRows.Select(row => row.Number ?? ""));
			break;
		case "add-members":
			lock (addMembersLock)
			{
				numbers.AddRange(addMembersNumbers);
			}
			break;
		case "number-checker":
			lock (numberCheckerLock)
			{
				numbers.AddRange(numberCheckerEntries.Select(entry => string.IsNullOrEmpty(entry.Normalized) ? entry.Number ?? "" : entry.Normalized));
			}
			break;
		}
		return numbers;
	}

	/// <summary>Removes WhatsApp ids (number@lid, number@c.us) from the text and returns them in a normalized form.</summary>
	private static List<string> NumbersTakeWhatsAppIds(ref string text)
	{
		List<string> ids = new List<string>();
		if (string.IsNullOrEmpty(text) || text.IndexOf('@') < 0)
		{
			return ids;
		}
		text = WhatsAppIdPattern.Replace(text, match =>
		{
			string suffix = match.Groups[1].Value.ToLowerInvariant();
			string digits = PhoneNormalizer.Digits(match.Value.Substring(0, match.Value.IndexOf('@')));
			if (suffix == "lid" || suffix == "uid")
			{
				ids.Add(digits + "@lid");
			}
			else
			{
				string number = PhoneNormalizer.Normalize(digits, true, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
				ids.Add((number.Length > 0 ? number : digits) + "@c.us");
			}
			return " ";
		});
		return ids;
	}

	/// <summary>Numbers and ids in a paste, in order, for tools that keep one number per row (add members, number checker).</summary>
	private static List<string> NumbersForTool(string text, out ContactParseResult parsed)
	{
		string rest = text ?? "";
		List<string> values = NumbersTakeWhatsAppIds(ref rest);
		parsed = ContactTextParser.Parse(rest, null, int.MaxValue);
		values.AddRange(parsed.Contacts.Select(contact => contact.Number));
		return values;
	}

	/// <summary>
	/// 1.0.20: "Import file" on the Send page. Any file the contacts import reads (Excel, CSV, text, vCard, JSON); its
	/// numbers and names come back as text for the Send page's numbers box ("+966501234567 Ahmed" per line), so the
	/// same box, count and parser are used whether the numbers were pasted or imported. Nothing is added to the contacts.
	/// </summary>
	private WebCommandResult NumbersFromFile()
	{
		string path = PickImportFile("Choose a file with phone numbers", "اختر ملفًا فيه أرقام الهواتف");
		if (path == null)
		{
			return new WebCommandResult { Data = new { cancelled = true } };
		}
		return new WebCommandResult
		{
			Async = () => Task.Run<object>(() =>
			{
				ContactFileImportResult result = ImportContactsFromFile(path, null, ContactLists.MaxMembers);
				System.Text.StringBuilder text = new System.Text.StringBuilder();
				foreach (ImportedContact contact in result.Contacts)
				{
					string number = (contact.Number ?? "").Trim();
					if (number.Length == 0)
					{
						continue;
					}
					string name = string.Join(" ", (contact.Name ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
					// A name made only of digits would be read as a second number; it is left out.
					if (name.Length > 0 && Regex.IsMatch(name, @"^[\d\s+\-().\u0660-\u0669\u06F0-\u06F9]+$"))
					{
						name = "";
					}
					text.Append(number.IndexOf('@') >= 0 || number.StartsWith("+", StringComparison.Ordinal) ? number : "+" + number);
					if (name.Length > 0)
					{
						text.Append(' ').Append(name);
					}
					text.Append('\n');
				}
				return new
				{
					cancelled = false,
					fileName = System.IO.Path.GetFileName(path),
					count = result.Contacts.Count,
					invalid = result.Invalid,
					duplicates = result.Duplicates,
					text = text.ToString()
				};
			})
		};
	}

	private static string NumbersClipboardText()
	{
		try
		{
			if (!Clipboard.ContainsText())
			{
				return "";
			}
			string text = Clipboard.GetText(TextDataFormat.UnicodeText) ?? "";
			return text.Length > NumbersClipboardLimit ? "" : text;
		}
		catch (Exception)
		{
			// Another app can hold the clipboard open; the paste box then simply opens empty.
			return "";
		}
	}
}
