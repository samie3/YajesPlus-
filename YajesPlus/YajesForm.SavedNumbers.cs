using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private bool inboxNumbersLoadFailed;

	private sealed class InboxSavedNumber
	{
		[JsonProperty("number")]
		public string Number { get; set; } = "";

		[JsonProperty("name")]
		public string Name { get; set; } = "";

		[JsonProperty("direction")]
		public string Direction { get; set; } = "in";

		[JsonProperty("count")]
		public int Count { get; set; } = 1;

		[JsonProperty("inCount")]
		public int InCount { get; set; }

		[JsonProperty("outCount")]
		public int OutCount { get; set; }

		[JsonProperty("label")]
		public string Label { get; set; } = "";

		[JsonProperty("firstSeen")]
		public string FirstSeen { get; set; } = "";

		[JsonProperty("lastSeen")]
		public string LastSeen { get; set; } = "";

		/// <summary>1.0.27: the linked id ("lid:1363...") this number was seen under, when WhatsApp gave it.</summary>
		[JsonProperty("lid", NullValueHandling = NullValueHandling.Ignore)]
		public string Lid { get; set; }
	}

	private sealed class InboxSavedNumbersFile
	{
		[JsonProperty("numbers")]
		public List<InboxSavedNumber> Numbers { get; set; } = new List<InboxSavedNumber>();
	}

	private readonly object inboxNumbersLock = new object();

	private List<InboxSavedNumber> inboxSavedNumbers;

	private bool inboxNumbersDirty;

	private DateTime inboxNumbersSavedAt = DateTime.MinValue;

	private static string InboxNumbersPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "auto-numbers.json");
	}

	private static InboxSavedNumber InboxCloneNumber(InboxSavedNumber source)
	{
		return new InboxSavedNumber
		{
			Number = source.Number ?? "",
			Name = source.Name ?? "",
			Direction = source.Direction == "out" ? "out" : "in",
			Count = Math.Max(1, source.Count),
			InCount = Math.Max(0, source.InCount),
			OutCount = Math.Max(0, source.OutCount),
			Label = source.Label ?? "",
			FirstSeen = source.FirstSeen ?? "",
			LastSeen = source.LastSeen ?? "",
			Lid = source.Lid
		};
	}

	/// <summary>1.0.27: the key of a saved row: "+9665..." for a phone number, "lid:1363..." for a chat WhatsApp shows
	/// only by its linked id (an id, never a number), "" for anything else.</summary>
	private static string InboxEntryKey(string raw)
	{
		string lid = YajesPlus.Contacts.WaJid.LidKey(raw);
		return lid.Length > 0 ? lid : InboxNormalizeNumber(raw);
	}

	/// <summary>1.0.27: cleans one row saved by 1.0.26 or older. A "number" that is really a linked id ("+1363..." with
	/// 14-15 digits no numbering plan uses) gets its real number back from its label or name when 1.0.26 put the
	/// formatted number there ("+966 55 326 5524"), otherwise it is kept as the id "lid:1363..." (shown as "unknown
	/// number"); labels lose "[in]" / "-in" and repeated words. Nothing is deleted. Returns true when it changed.</summary>
	private static bool InboxMigrateEntry(InboxSavedNumber item)
	{
		bool changed = false;
		string number = (item.Number ?? "").Trim();
		if (!YajesPlus.Contacts.WaJid.IsLid(number) && YajesPlus.Contacts.WaJid.LooksLikeLidDigits(number))
		{
			string digits = new string(number.Where(char.IsDigit).ToArray());
			string recovered = YajesPlus.Contacts.WaJid.PhoneInText(item.Label);
			if (recovered.Length == 0)
			{
				recovered = YajesPlus.Contacts.WaJid.PhoneInText(item.Name);
			}
			item.Lid = YajesPlus.Contacts.WaJid.LidPrefix + digits;
			item.Number = recovered.Length > 0 ? recovered : item.Lid;
			changed = true;
		}
		string name = YajesPlus.Contacts.WaJid.CleanName(item.Name);
		string label = YajesPlus.Contacts.WaJid.CleanName(item.Label);
		if (name != (item.Name ?? "") || label != (item.Label ?? ""))
		{
			item.Name = name;
			item.Label = label;
			changed = true;
		}
		return changed;
	}

	/// <summary>1.0.27: WhatsApp gave the number of a linked id: the row saved under the id becomes that number (its
	/// counts are added to the number's row when there is one).</summary>
	private void InboxMergeLidIntoPhone(string lidKey, string phone)
	{
		if (string.IsNullOrEmpty(lidKey) || string.IsNullOrEmpty(phone))
		{
			return;
		}
		try
		{
			lock (inboxNumbersLock)
			{
				InboxEnsureNumbersLoadedLocked();
				InboxSavedNumber lidRow = inboxSavedNumbers.FirstOrDefault(item => item.Number == lidKey);
				if (lidRow == null)
				{
					return;
				}
				InboxSavedNumber phoneRow = inboxSavedNumbers.FirstOrDefault(item => item.Number == phone);
				if (phoneRow == null)
				{
					lidRow.Number = phone;
					lidRow.Lid = lidKey;
				}
				else
				{
					phoneRow.InCount += lidRow.InCount;
					phoneRow.OutCount += lidRow.OutCount;
					phoneRow.Count = phoneRow.InCount + phoneRow.OutCount;
					phoneRow.Direction = phoneRow.InCount > 0 && phoneRow.OutCount > 0 ? "both" : (phoneRow.OutCount > 0 ? "out" : "in");
					phoneRow.Lid = lidKey;
					if (string.IsNullOrWhiteSpace(phoneRow.Name))
					{
						phoneRow.Name = lidRow.Name;
					}
					if (string.IsNullOrWhiteSpace(phoneRow.Label))
					{
						phoneRow.Label = lidRow.Label;
					}
					if (string.CompareOrdinal(lidRow.LastSeen ?? "", phoneRow.LastSeen ?? "") > 0)
					{
						phoneRow.LastSeen = lidRow.LastSeen;
					}
					inboxSavedNumbers.Remove(lidRow);
				}
				inboxNumbersDirty = true;
				InboxPersistNumbersLocked(false);
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
	}

	private static string InboxDirectionFilter(string value)
	{
		string text = (value ?? "").Trim().ToLowerInvariant();
		return text == "in" || text == "out" ? text : "all";
	}

	private void InboxEnsureNumbersLoadedLocked()
	{
		if (inboxSavedNumbers != null)
		{
			return;
		}
		List<InboxSavedNumber> loaded = new List<InboxSavedNumber>();
		try
		{
			string path = InboxNumbersPath();
			if (File.Exists(path))
			{
				string json = File.ReadAllText(path, Encoding.UTF8);
				if (!string.IsNullOrWhiteSpace(json))
				{
					InboxSavedNumbersFile file = JsonConvert.DeserializeObject<InboxSavedNumbersFile>(json);
					if (file != null && file.Numbers != null)
					{
						loaded = file.Numbers;
					}
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			try
			{
				string path = InboxNumbersPath();
				string backup = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss");
				if (File.Exists(path))
				{
					File.Move(path, backup);
				}
			}
			catch (Exception moveError)
			{
				InboxLogError(moveError);
				inboxNumbersLoadFailed = true;
			}
		}
		Dictionary<string, InboxSavedNumber> map = new Dictionary<string, InboxSavedNumber>(StringComparer.Ordinal);
		bool migrated = false;
		foreach (InboxSavedNumber item in loaded)
		{
			if (item == null)
			{
				continue;
			}
			migrated |= InboxMigrateEntry(item);
			string number = InboxEntryKey(item.Number);
			if (number.Length == 0)
			{
				continue;
			}
			int itemIn = Math.Max(0, item.InCount);
			int itemOut = Math.Max(0, item.OutCount);
			if (itemIn == 0 && itemOut == 0)
			{
				if (item.Direction == "out")
				{
					itemOut = Math.Max(1, item.Count);
				}
				else
				{
					itemIn = Math.Max(1, item.Count);
				}
			}
			if (map.TryGetValue(number, out InboxSavedNumber existing))
			{
				existing.InCount += itemIn;
				existing.OutCount += itemOut;
				existing.Count = existing.InCount + existing.OutCount;
				existing.Direction = existing.InCount > 0 && existing.OutCount > 0 ? "both" : (existing.OutCount > 0 ? "out" : "in");
				if (!string.IsNullOrWhiteSpace(item.Name))
				{
					existing.Name = InboxShortenText(item.Name, 120);
				}
				if (!string.IsNullOrWhiteSpace(item.Label))
				{
					existing.Label = InboxShortenText(item.Label, 40);
				}
				if (!string.IsNullOrEmpty(item.FirstSeen) && (string.IsNullOrEmpty(existing.FirstSeen) || string.CompareOrdinal(item.FirstSeen, existing.FirstSeen) < 0))
				{
					existing.FirstSeen = item.FirstSeen;
				}
				if (!string.IsNullOrEmpty(item.LastSeen) && string.CompareOrdinal(item.LastSeen, existing.LastSeen) > 0)
				{
					existing.LastSeen = item.LastSeen;
				}
				continue;
			}
			InboxSavedNumber entry = InboxCloneNumber(item);
			entry.Number = number;
			entry.InCount = itemIn;
			entry.OutCount = itemOut;
			entry.Count = itemIn + itemOut;
			entry.Direction = entry.InCount > 0 && entry.OutCount > 0 ? "both" : (entry.OutCount > 0 ? "out" : "in");
			entry.Name = InboxShortenText(entry.Name, 120);
			entry.Label = InboxShortenText(entry.Label, 40);
			map[number] = entry;
		}
		inboxSavedNumbers = map.Values.OrderBy(entry => entry.FirstSeen ?? "").ThenBy(entry => entry.Number).ToList();
		if (migrated && !inboxNumbersLoadFailed)
		{
			// One copy of the file as 1.0.26 left it, then the cleaned list (nothing removed).
			try
			{
				string path = InboxNumbersPath();
				string backup = path + ".before-1.0.27";
				if (File.Exists(path) && !File.Exists(backup))
				{
					File.Copy(path, backup);
				}
				inboxNumbersDirty = true;
				InboxPersistNumbersLocked(true);
				InboxLogError(new InvalidOperationException("1.0.27: saved numbers cleaned (linked ids, labels); the old file is kept as " + Path.GetFileName(backup)));
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
			}
		}
	}

	private static string InboxShortenText(string value, int max)
	{
		string text = (value ?? "").Trim();
		return text.Length > max ? text.Substring(0, max) : text;
	}

	private void InboxPersistNumbersLocked(bool force)
	{
		if (inboxSavedNumbers == null)
		{
			return;
		}
		if (inboxNumbersLoadFailed)
		{
			inboxNumbersDirty = true;
			return;
		}
		if (!force && !inboxNumbersDirty)
		{
			return;
		}
		if (!force && (DateTime.UtcNow - inboxNumbersSavedAt).TotalMilliseconds < 3000)
		{
			inboxNumbersDirty = true;
			return;
		}
		InboxSavedNumbersFile file = new InboxSavedNumbersFile
		{
			Numbers = inboxSavedNumbers
		};
		InboxWriteFileAtomic(InboxNumbersPath(), JsonConvert.SerializeObject(file, Formatting.Indented));
		inboxNumbersDirty = false;
		inboxNumbersSavedAt = DateTime.UtcNow;
	}

	private void InboxRecordNumber(string number, string name, string direction, string label = "")
	{
		try
		{
			string normalized = InboxEntryKey(number);
			if (normalized.Length == 0)
			{
				return;
			}
			string dir = string.Equals(direction, "out", StringComparison.OrdinalIgnoreCase) ? "out" : "in";
			// 1.0.27: one clean name, never a phone number, "[in]" or a repeated WhatsApp name.
			string cleanName = InboxShortenText(YajesPlus.Contacts.WaJid.CleanName(name), 120);
			string cleanLabel = InboxShortenText(YajesPlus.Contacts.WaJid.CleanName(label), 40);
			string now = InboxStamp(DateTime.UtcNow);
			lock (inboxNumbersLock)
			{
				InboxEnsureNumbersLoadedLocked();
				InboxSavedNumber entry = inboxSavedNumbers.FirstOrDefault(item => item.Number == normalized);
				if (entry == null)
				{
					if (inboxSavedNumbers.Count >= 20000)
					{
						return;
					}
					entry = new InboxSavedNumber
					{
						Number = normalized,
						Name = cleanName,
						Direction = dir,
						Count = 1,
						InCount = dir == "in" ? 1 : 0,
						OutCount = dir == "out" ? 1 : 0,
						Label = cleanLabel,
						FirstSeen = now,
						LastSeen = now
					};
					inboxSavedNumbers.Add(entry);
				}
				else
				{
					if (dir == "out")
					{
						entry.OutCount = Math.Max(1, entry.OutCount + 1);
					}
					else
					{
						entry.InCount = Math.Max(1, entry.InCount + 1);
					}
					entry.Count = Math.Max(1, entry.InCount + entry.OutCount);
					entry.Direction = entry.InCount > 0 && entry.OutCount > 0 ? "both" : (entry.OutCount > 0 ? "out" : "in");
					if (cleanName.Length > 0)
					{
						entry.Name = cleanName;
					}
					if (cleanLabel.Length > 0 && string.IsNullOrWhiteSpace(entry.Label))
					{
						entry.Label = cleanLabel;
					}
					if (string.IsNullOrEmpty(entry.FirstSeen))
					{
						entry.FirstSeen = now;
					}
					entry.LastSeen = now;
				}
				inboxNumbersDirty = true;
				InboxPersistNumbersLocked(false);
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
	}

	internal void InboxRecordOutgoing(string number, string name)
	{
		InboxRecordNumber(number, name, "out");
	}

	private void InboxFlushNumbers()
	{
		try
		{
			lock (inboxNumbersLock)
			{
				if (inboxSavedNumbers == null || !inboxNumbersDirty)
				{
					return;
				}
				InboxPersistNumbersLocked(true);
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
	}

	private string InboxSavedName(string number)
	{
		lock (inboxNumbersLock)
		{
			InboxEnsureNumbersLoadedLocked();
			InboxSavedNumber entry = inboxSavedNumbers.FirstOrDefault(item => item.Number == number && !string.IsNullOrWhiteSpace(item.Name));
			return entry?.Name ?? "";
		}
	}

	private int InboxNumbersStats(out int incoming, out int outgoing)
	{
		lock (inboxNumbersLock)
		{
			InboxEnsureNumbersLoadedLocked();
			incoming = inboxSavedNumbers.Sum(entry => Math.Max(0, entry.InCount));
			outgoing = inboxSavedNumbers.Sum(entry => Math.Max(0, entry.OutCount));
			return inboxSavedNumbers.Count;
		}
	}

	private List<InboxSavedNumber> InboxSavedSnapshot(out int incoming, out int outgoing)
	{
		lock (inboxNumbersLock)
		{
			InboxEnsureNumbersLoadedLocked();
			incoming = inboxSavedNumbers.Sum(entry => Math.Max(0, entry.InCount));
			outgoing = inboxSavedNumbers.Sum(entry => Math.Max(0, entry.OutCount));
			return inboxSavedNumbers.Select(InboxCloneNumber).ToList();
		}
	}

	private static IEnumerable<InboxSavedNumber> InboxSavedFilter(IEnumerable<InboxSavedNumber> source, string query, string direction)
	{
		string text = (query ?? "").Trim();
		foreach (InboxSavedNumber entry in source)
		{
			if (direction == "in" && entry.InCount <= 0)
			{
				continue;
			}
			if (direction == "out" && entry.OutCount <= 0)
			{
				continue;
			}
			if (text.Length > 0
				&& (entry.Number ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0
				&& (entry.Name ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0
				&& (entry.Label ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			yield return entry;
		}
	}

	private object InboxSavedListData(JObject payload)
	{
		string query = (payload.Value<string>("search") ?? "").Trim();
		string direction = InboxDirectionFilter(payload.Value<string>("direction"));
		int page = Math.Max(1, payload.Value<int?>("page") ?? 1);
		int pageSize = Math.Max(10, Math.Min(500, payload.Value<int?>("pageSize") ?? 100));
		List<InboxSavedNumber> all = InboxSavedSnapshot(out int inCount, out int outCount);
		List<InboxSavedNumber> filtered = InboxSavedFilter(all, query, direction)
			.OrderByDescending(entry => entry.LastSeen ?? "")
			.ThenBy(entry => entry.Number, StringComparer.Ordinal)
			.ToList();
		int pages = Math.Max(1, (filtered.Count + pageSize - 1) / pageSize);
		page = Math.Min(page, pages);
		int start = (page - 1) * pageSize;
		List<object> numbers = filtered
			.Skip(start)
			.Take(pageSize)
			.Select(entry => (object)new
			{
				number = entry.Number,
				unknown = YajesPlus.Contacts.WaJid.IsLid(entry.Number),
				lid = YajesPlus.Contacts.WaJid.IsLid(entry.Number) ? entry.Number.Substring(YajesPlus.Contacts.WaJid.LidPrefix.Length) : "",
				name = entry.Name,
				label = entry.Label,
				direction = entry.Direction,
				count = entry.Count,
				inCount = entry.InCount,
				outCount = entry.OutCount,
				firstSeen = entry.FirstSeen,
				lastSeen = entry.LastSeen
			})
			.ToList();
		return new
		{
			total = all.Count,
			filtered = filtered.Count,
			page,
			pageSize,
			pages,
			counts = new
			{
				all = all.Count,
				@in = inCount,
				@out = outCount
			},
			numbers
		};
	}

	private WebCommandResult InboxSavedCommand(JObject payload)
	{
		string action = (payload.Value<string>("action") ?? "list").Trim().ToLowerInvariant();
		switch (action)
		{
		case "delete":
			return InboxSavedDelete(payload);
		case "clear":
			return InboxSavedClear(payload);
		case "export":
			return InboxSavedExport(payload);
		case "add-to-contacts":
			return InboxSavedAddToContacts(payload);
		case "label":
			return InboxSavedLabel(payload);
		case "export-vcard":
			return InboxSavedExportVCard(payload);
		case "export-google":
			return InboxSavedExportGoogle(payload);
		default:
			return new WebCommandResult { Data = InboxSavedListData(payload) };
		}
	}

	private WebCommandResult InboxSavedLabel(JObject payload)
	{
		string number = InboxEntryKey(payload.Value<string>("number") ?? "");
		string label = InboxShortenText(payload.Value<string>("label") ?? "", 40);
		if (number.Length == 0)
		{
			throw new InvalidOperationException(InboxText("Enter a valid number.", "أدخل رقمًا صالحًا."));
		}
		lock (inboxNumbersLock)
		{
			InboxEnsureNumbersLoadedLocked();
			InboxSavedNumber entry = inboxSavedNumbers.FirstOrDefault(item => item.Number == number);
			if (entry == null)
			{
				throw new InvalidOperationException(InboxText("That saved number no longer exists.", "هذا الرقم المحفوظ لم يعد موجودًا."));
			}
			entry.Label = label;
			inboxNumbersDirty = true;
			InboxPersistNumbersLocked(true);
		}
		return new WebCommandResult { Data = InboxSavedListData(payload) };
	}

	private WebCommandResult InboxSavedExportVCard(JObject payload)
	{
		List<InboxSavedNumber> rows = InboxSavedFilteredForExport(payload);
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(InboxText("There are no saved numbers to export.", "لا توجد أرقام محفوظة للتصدير."));
		}
		string path = InboxExportFile(InboxText("Yajes Saved Numbers", "أرقام ياجس"), ".vcf");
		StringBuilder builder = new StringBuilder();
		foreach (InboxSavedNumber row in rows)
		{
			string name = !string.IsNullOrWhiteSpace(row.Label) ? row.Label : (!string.IsNullOrWhiteSpace(row.Name) ? row.Name : row.Number);
			builder.AppendLine("BEGIN:VCARD");
			builder.AppendLine("VERSION:3.0");
			builder.AppendLine("FN:" + name.Replace("\r", "").Replace("\n", " "));
			builder.AppendLine("N:;" + name.Replace("\r", "").Replace("\n", " ") + ";;;");
			builder.AppendLine("TEL;TYPE=CELL:" + row.Number);
			if (!string.IsNullOrWhiteSpace(row.Label))
			{
				builder.AppendLine("NOTE:" + row.Label.Replace("\r", "").Replace("\n", " "));
			}
			builder.AppendLine("END:VCARD");
		}
		File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
		return new WebCommandResult { Data = new { path, exported = rows.Count } };
	}

	private WebCommandResult InboxSavedExportGoogle(JObject payload)
	{
		List<InboxSavedNumber> rows = InboxSavedFilteredForExport(payload);
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(InboxText("There are no saved numbers to export.", "لا توجد أرقام محفوظة للتصدير."));
		}
		string path = InboxExportFile(InboxText("Yajes Google Contacts", "جهات ياجس"), ".csv");
		string[] headers =
		{
			"Name", "Given Name", "Family Name", "Additional Name", "Name Prefix", "Name Suffix", "Nickname", "File As",
			"Organization Name", "Organization Title", "Organization Department", "Birthday", "Notes", "Photo", "Labels",
			"E-mail 1 - Type", "E-mail 1 - Value", "Phone 1 - Type", "Phone 1 - Value", "Phone 2 - Type", "Phone 2 - Value",
			"Address 1 - Type", "Address 1 - Formatted", "Address 1 - Street", "Address 1 - City", "Address 1 - Region",
			"Address 1 - Postal Code", "Address 1 - Country", "Website 1 - Type", "Website 1 - Value", "Group Membership"
		};
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(string.Join(",", headers));
		foreach (InboxSavedNumber row in rows)
		{
			string name = !string.IsNullOrWhiteSpace(row.Label) ? row.Label : (!string.IsNullOrWhiteSpace(row.Name) ? row.Name : row.Number);
			string[] cells = new string[headers.Length];
			cells[0] = name;
			cells[7] = name;
			cells[12] = row.Label ?? "";
			cells[17] = "Mobile";
			cells[18] = row.Number;
			builder.AppendLine(string.Join(",", cells.Select(InboxCsvEscape)));
		}
		File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		return new WebCommandResult { Data = new { path, exported = rows.Count } };
	}

	private List<InboxSavedNumber> InboxSavedFilteredForExport(JObject payload)
	{
		JObject listPayload = new JObject
		{
			["search"] = payload.Value<string>("search") ?? "",
			["direction"] = payload.Value<string>("direction") ?? "all",
			["page"] = 1,
			["pageSize"] = 500
		};
		List<InboxSavedNumber> all = InboxSavedSnapshot(out int inCount, out int outCount);
		// 1.0.27: a row with only a linked id has no phone number to export.
		return InboxSavedFilter(all, listPayload.Value<string>("search"), InboxDirectionFilter(listPayload.Value<string>("direction"))).Where(entry => !YajesPlus.Contacts.WaJid.IsLid(entry.Number)).ToList();
	}

	private static string InboxCsvEscape(string value)
	{
		string text = value ?? "";
		return text.Contains(",") || text.Contains("\"") || text.Contains("\n") || text.Contains("\r")
			? "\"" + text.Replace("\"", "\"\"") + "\""
			: text;
	}

	private WebCommandResult InboxSavedDelete(JObject payload)
	{
		string number = InboxEntryKey(payload.Value<string>("number") ?? "");
		string direction = InboxDirectionFilter(payload.Value<string>("direction"));
		int removed = 0;
		if (number.Length > 0)
		{
			try
			{
				lock (inboxNumbersLock)
				{
					InboxEnsureNumbersLoadedLocked();
					removed = inboxSavedNumbers.RemoveAll(entry => entry.Number == number && (direction == "all" || (direction == "in" ? entry.InCount > 0 : entry.OutCount > 0)));
					if (removed > 0)
					{
						inboxNumbersDirty = true;
						InboxPersistNumbersLocked(true);
					}
				}
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
				throw new InvalidOperationException(InboxText("The saved number could not be deleted.", "تعذر حذف الرقم المحفوظ."));
			}
		}
		JObject data = JObject.FromObject(InboxSavedListData(payload));
		data["removed"] = removed;
		return new WebCommandResult { Data = data };
	}

	private WebCommandResult InboxSavedClear(JObject payload)
	{
		string direction = InboxDirectionFilter(payload.Value<string>("direction"));
		int removed = 0;
		try
		{
			lock (inboxNumbersLock)
			{
				InboxEnsureNumbersLoadedLocked();
				if (direction == "all")
				{
					removed = inboxSavedNumbers.Count;
					inboxSavedNumbers.Clear();
				}
				else
				{
					removed = inboxSavedNumbers.RemoveAll(entry => direction == "all" || (direction == "in" ? entry.InCount > 0 : entry.OutCount > 0));
				}
				inboxNumbersDirty = true;
				InboxPersistNumbersLocked(true);
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			throw new InvalidOperationException(InboxText("The saved numbers could not be cleared.", "تعذر مسح الأرقام المحفوظة."));
		}
		JObject data = JObject.FromObject(InboxSavedListData(payload));
		data["removed"] = removed;
		return new WebCommandResult { Data = data };
	}

	private static string InboxExportFolder()
	{
		string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Yajes Plus", "Exports");
		Directory.CreateDirectory(folder);
		return folder;
	}

	private static string InboxExportFile(string prefix, string extension)
	{
		string name = prefix + " " + DateTime.Now.ToString("yyyy-MM-dd HHmm") + extension;
		foreach (char invalid in Path.GetInvalidFileNameChars())
		{
			name = name.Replace(invalid, '-');
		}
		return Path.Combine(InboxExportFolder(), name);
	}

	private WebCommandResult InboxSavedExport(JObject payload)
	{
		string query = (payload.Value<string>("search") ?? "").Trim();
		string direction = InboxDirectionFilter(payload.Value<string>("direction"));
		List<InboxSavedNumber> all = InboxSavedSnapshot(out _, out _);
		List<InboxSavedNumber> rows = InboxSavedFilter(all, query, direction)
			.Where(entry => !YajesPlus.Contacts.WaJid.IsLid(entry.Number))
			.OrderByDescending(entry => entry.LastSeen ?? "")
			.ThenBy(entry => entry.Number, StringComparer.Ordinal)
			.ToList();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(InboxText("There are no saved numbers to export.", "لا توجد أرقام محفوظة للتصدير."));
		}
		string path = InboxExportFile(InboxText("Yajes Saved Numbers", "أرقام ياجس"), ".csv");
		try
		{
			using (StreamWriter writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
			{
				writer.WriteLine(string.Join(",", new[]
				{
					CsvEscape(InboxText("Number", "الرقم")),
					CsvEscape(InboxText("Name", "الاسم")),
					CsvEscape(InboxText("Direction", "الاتجاه")),
					CsvEscape(InboxText("Count", "العدد")),
					CsvEscape(InboxText("First seen", "أول ظهور")),
					CsvEscape(InboxText("Last seen", "آخر ظهور"))
				}));
				foreach (InboxSavedNumber entry in rows)
				{
					writer.WriteLine(string.Join(",", new[]
					{
						CsvEscape(entry.Number),
						CsvEscape(entry.Name),
						CsvEscape(entry.Direction == "out" ? InboxText("Outgoing", "صادر") : InboxText("Incoming", "وارد")),
						CsvEscape(entry.Count.ToString(CultureInfo.InvariantCulture)),
						CsvEscape(entry.FirstSeen),
						CsvEscape(entry.LastSeen)
					}));
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			throw new InvalidOperationException(InboxText("The CSV file could not be written: ", "تعذرت كتابة ملف CSV: ") + ex.Message);
		}
		JObject data = JObject.FromObject(InboxSavedListData(payload));
		data["cancelled"] = false;
		data["path"] = path;
		data["exported"] = rows.Count;
		return new WebCommandResult { Data = data };
	}

	private WebCommandResult InboxSavedAddToContacts(JObject payload)
	{
		List<string> wanted = new List<string>();
		JArray array = payload["numbers"] as JArray;
		if (array != null)
		{
			foreach (JToken token in array)
			{
				string raw = token.Type == JTokenType.Object ? token.Value<string>("number") : token.ToString();
				string normalized = InboxNormalizeNumber(raw);
				if (normalized.Length > 0 && !wanted.Contains(normalized))
				{
					wanted.Add(normalized);
				}
			}
		}
		string single = InboxNormalizeNumber(payload.Value<string>("number") ?? "");
		if (single.Length > 0 && !wanted.Contains(single))
		{
			wanted.Add(single);
		}
		string direction = InboxDirectionFilter(payload.Value<string>("direction"));
		List<InboxSavedNumber> targets = new List<InboxSavedNumber>();
		if (wanted.Count > 0)
		{
			lock (inboxNumbersLock)
			{
				InboxEnsureNumbersLoadedLocked();
				targets = inboxSavedNumbers
					.Where(entry => wanted.Contains(entry.Number) && (direction == "all" || (direction == "in" ? entry.InCount > 0 : entry.OutCount > 0)))
					.GroupBy(entry => entry.Number, StringComparer.Ordinal)
					.Select(group => InboxCloneNumber(group.First()))
					.ToList();
			}
		}
		int added = 0;
		if (targets.Count > 0 && gridTargets != null)
		{
			HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
			foreach (DataGridViewRow row in gridTargets.Rows)
			{
				if (row.IsNewRow)
				{
					continue;
				}
				string normalized = InboxNormalizeNumber(Convert.ToString(row.Cells[0].Value) ?? "");
				if (normalized.Length > 0)
				{
					existing.Add(normalized);
				}
			}
			foreach (InboxSavedNumber target in targets)
			{
				if (!existing.Add(target.Number))
				{
					continue;
				}
				string contactNumber = target.Number.StartsWith("+", StringComparison.Ordinal) ? target.Number.Substring(1) : target.Number;
				int index = gridTargets.Rows.Add();
				gridTargets.Rows[index].Cells[0].Value = contactNumber;
				if (gridTargets.Columns.Count > 1)
				{
					gridTargets.Rows[index].Cells[1].Value = !string.IsNullOrWhiteSpace(target.Label) ? target.Label : (target.Name ?? "");
				}
				added++;
			}
			if (added > 0)
			{
				RefreshMainScreens();
				PushWebState();
			}
		}
		JObject data = JObject.FromObject(InboxSavedListData(payload));
		data["added"] = added;
		data["skipped"] = Math.Max(0, wanted.Count - added);
		return new WebCommandResult { Data = data };
	}
}
