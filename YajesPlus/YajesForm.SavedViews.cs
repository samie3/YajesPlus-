using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Contacts;
using YajesPlus.GoogleMaps;

namespace YajesPlus;

/// <summary>
/// Saved views for Contacts and Leads (WebUI/contacts-plus.js and pages/leads.js): a named filter + sort the user can
/// pick and delete, kept in saved-views.json in the app's data folder. Also the data those lists draw from:
///   contacts-view.rows — every contact (number, name, city, tags, messaged before), plus the saved lists;
///   leads-view.rows    — one window of the Google Maps leads for a filter (the page draws only the rows on screen);
///   leads-view.facets  — categories and cities found in the leads, for the filter suggestions;
///   leads-view.export / leads-view.to-contacts — the same as the Leads buttons, for the filtered leads.
/// "Messaged" = the number is in the Safety Center's sent history.
/// </summary>
public partial class YajesForm
{
	private static readonly bool savedViewsCommandsRegistered = RegisterToolCommands("views.", (form, type, payload) => form.ExecuteSavedViewsCommand(type, payload));

	private static readonly bool contactsViewCommandsRegistered = RegisterToolCommands("contacts-view.", (form, type, payload) => form.ExecuteContactsViewCommand(type, payload));

	private static readonly bool leadsViewCommandsRegistered = RegisterToolCommands("leads-view.", (form, type, payload) => form.ExecuteLeadsViewCommand(type, payload));

	private const int SavedViewsMax = 50;

	private JObject savedViews;

	private sealed class LeadViewRow
	{
		public MapsPlaceRow Row;

		public string PhoneKey = "";

		public string City = "";
	}

	private List<LeadViewRow> leadViewCache;

	private string leadViewSignature = "";

	private static string ViewsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	// ---- Saved views ----

	private static string SavedViewsPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "saved-views.json");
	}

	private JObject SavedViews()
	{
		if (savedViews != null)
		{
			return savedViews;
		}
		JObject data = null;
		try
		{
			string path = SavedViewsPath();
			if (File.Exists(path))
			{
				data = JObject.Parse(File.ReadAllText(path));
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("SavedViews.Load", ex);
			try
			{
				File.Copy(SavedViewsPath(), SavedViewsPath() + ".damaged-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture), overwrite: true);
			}
			catch (Exception)
			{
			}
		}
		savedViews = data ?? new JObject();
		return savedViews;
	}

	private void SaveSavedViews()
	{
		string path = SavedViewsPath();
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			Utils.WriteAllTextAtomic(path, SavedViews().ToString(Formatting.None));
		}
		catch (Exception ex)
		{
			Utils.LogError("SavedViews.Save", ex);
			throw new InvalidOperationException(ViewsText("The view could not be saved. Check that the data folder can be written to.", "تعذر حفظ العرض. تأكد من إمكانية الكتابة في مجلد البيانات."));
		}
	}

	private static string ViewScope(string scope)
	{
		return scope == "leads" ? "leads" : "contacts";
	}

	private JArray ScopeViews(string scope)
	{
		JObject data = SavedViews();
		if (!(data[scope] is JArray list))
		{
			list = new JArray();
			data[scope] = list;
		}
		return list;
	}

	private WebCommandResult ExecuteSavedViewsCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		string scope = ViewScope(payload.Value<string>("scope"));
		JArray views = ScopeViews(scope);
		switch ((type ?? "").ToLowerInvariant())
		{
		case "views.list":
			return new WebCommandResult { Data = new { views } };
		case "views.save":
		{
			string name = (payload.Value<string>("name") ?? "").Trim();
			if (name.Length > 60)
			{
				name = name.Substring(0, 60).Trim();
			}
			if (name.Length == 0)
			{
				throw new InvalidOperationException(ViewsText("Give the view a name.", "اكتب اسمًا للعرض."));
			}
			JObject filter = payload["filter"] as JObject ?? new JObject();
			// Same name = update that view (save again after changing the filter).
			JObject existing = views.OfType<JObject>().FirstOrDefault(view => string.Equals(view.Value<string>("name"), name, StringComparison.CurrentCultureIgnoreCase));
			if (existing == null && views.Count >= SavedViewsMax)
			{
				throw new InvalidOperationException(ViewsText("You have the most views allowed. Delete one first.", "وصلت إلى الحد الأقصى للعروض. احذف عرضًا أولًا."));
			}
			if (existing == null)
			{
				existing = new JObject { ["id"] = Guid.NewGuid().ToString("N").Substring(0, 12) };
				views.Add(existing);
			}
			existing["name"] = name;
			existing["filter"] = filter;
			SaveSavedViews();
			return new WebCommandResult { Data = new { id = existing.Value<string>("id"), views } };
		}
		case "views.delete":
		{
			string id = payload.Value<string>("id") ?? "";
			JToken view = views.OfType<JObject>().FirstOrDefault(item => item.Value<string>("id") == id);
			if (view != null)
			{
				views.Remove(view);
				SaveSavedViews();
			}
			return new WebCommandResult { Data = new { views } };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	// ---- Who was messaged ----

	/// <summary>Numbers (digits) in the Safety Center's sent history.</summary>
	private HashSet<string> MessagedNumbers()
	{
		HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				if (safetyHistory?["numbers"] is JObject numbers)
				{
					foreach (JProperty property in numbers.Properties())
					{
						string key = SafetyNormalizeNumber(property.Name);
						if (key.Length > 0)
						{
							keys.Add(key);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("SavedViews.Messaged", ex);
		}
		return keys;
	}

	private static bool WasMessaged(HashSet<string> messaged, string phone, string normalized)
	{
		if (messaged.Count == 0)
		{
			return false;
		}
		return (normalized.Length > 0 && messaged.Contains(normalized)) || messaged.Contains(SafetyNormalizeNumber(phone));
	}

	// ---- Contacts ----

	private WebCommandResult ExecuteContactsViewCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "contacts-view.rows":
			return ContactsViewRows();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>Every contact as a compact row [rowIndex, number, name, city, tags, messaged 0/1, source, category, opted out 0/1/2]
	/// (50k contacts ≈ 3 MB). 1.0.27: only the cell values are read on the window thread; number normalisation, the
	/// sent history and the contacts store (a read of every saved person) run on a worker thread. Up to 1.0.26 all of
	/// it ran on the window thread each time Contacts opened.</summary>
	private WebCommandResult ContactsViewRows()
	{
		int cityColumn = -1;
		int tagsColumn = -1;
		for (int column = 2; column < gridTargets.Columns.Count; column++)
		{
			string header = gridTargets.Columns[column].HeaderText;
			if (cityColumn < 0 && ContactFileImporter.IsCityHeader(header))
			{
				cityColumn = column;
			}
			else if (tagsColumn < 0 && ContactFileImporter.IsTagsHeader(header))
			{
				tagsColumn = column;
			}
		}
		bool hasName = gridTargets.Columns.Count > 1;
		List<string[]> cells = new List<string[]>(gridTargets.Rows.Count);
		for (int index = 0; index < gridTargets.Rows.Count; index++)
		{
			// SharedRow + Cells[...].GetValue would be cheaper still, but Rows[i] keeps the exact 1.0.26 values.
			DataGridViewRow row = gridTargets.Rows[index];
			if (row.IsNewRow)
			{
				continue;
			}
			string phone = (Convert.ToString(row.Cells[0].Value) ?? "").Trim();
			string name = hasName ? (Convert.ToString(row.Cells[1].Value) ?? "").Trim() : "";
			if (phone.Length == 0 && name.Length == 0)
			{
				continue;
			}
			cells.Add(new[]
			{
				index.ToString(CultureInfo.InvariantCulture), phone, name,
				cityColumn >= 0 ? (Convert.ToString(row.Cells[cityColumn].Value) ?? "").Trim() : "",
				tagsColumn >= 0 ? (Convert.ToString(row.Cells[tagsColumn].Value) ?? "").Trim() : ""
			});
		}
		string countryCode = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		ContactListData data = AudienceData();
		var lists = data.Lists.Select(list => new { id = list.Id, name = list.Name, phones = list.Members.Select(member => member.Phone).ToList() }).ToList();
		return new WebCommandResult
		{
			Async = async delegate
			{
				return await Task.Run(() =>
				{
					HashSet<string> messaged = MessagedNumbers();
					// 1.0.28: row item 8 = 1 opted out (asked to stop), 2 on the block list, 0 neither.
					YajesPlus.Contacts.SendExclusions exclusions = SendExclusionsCurrent();
					// The contacts store adds what the list's own columns don't have (city and tags of Maps leads),
					// plus the source and category (row items 6 and 7).
					Dictionary<string, ContactRecord> store = StoreRecordsByKey();
					bool storeCity = false;
					bool storeTags = false;
					List<object[]> rows = new List<object[]>(cells.Count);
					foreach (string[] cell in cells)
					{
						string phone = cell[1];
						string city = cell[3];
						string tags = cell[4];
						string e164 = PhoneNormalizer.Normalize(phone, countryCode, autoPrefix);
						string source = "";
						string category = "";
						if (e164.Length > 0 && store.TryGetValue(e164, out ContactRecord record))
						{
							if (city.Length == 0 && record.City.Length > 0)
							{
								city = record.City;
								storeCity = true;
							}
							if (tags.Length == 0 && record.Tags.Length > 0)
							{
								tags = record.Tags;
								storeTags = true;
							}
							source = record.Source;
							category = record.Category;
						}
						bool sent = WasMessaged(messaged, phone, e164);
						string excluded = exclusions.Reason(phone);
						int stopped = excluded == YajesPlus.Contacts.SendExclusions.OptOutReason ? 1 : excluded.Length > 0 ? 2 : 0;
						rows.Add(new object[] { int.Parse(cell[0], CultureInfo.InvariantCulture), phone, cell[2], city, tags, sent ? 1 : 0, source, category, stopped });
					}
					return (object)new
					{
						total = rows.Count,
						hasCity = cityColumn >= 0 || storeCity,
						hasTags = tagsColumn >= 0 || storeTags,
						rows,
						lists = lists.Select(list => new { id = list.id, name = list.name, keys = list.phones.Select(ContactLists.Key).ToList() }).ToList()
					};
				});
			}
		};
	}

	// ---- Leads ----

	private WebCommandResult ExecuteLeadsViewCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "leads-view.rows":
			return new WebCommandResult { Data = LeadsViewRows(payload) };
		case "leads-view.facets":
			return new WebCommandResult { Data = LeadsViewFacets() };
		case "leads-view.export":
			return LeadsViewExport(payload);
		case "leads-view.to-contacts":
			return LeadsViewToContacts(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>All leads, read again only when the store changed (count or newest place differs).</summary>
	private List<LeadViewRow> LeadViewAll()
	{
		List<MapsPlaceRow> newest = MapsDb.QueryPlaces("", 0, 1, out int total);
		string signature = total.ToString(CultureInfo.InvariantCulture) + "|" + (newest.Count > 0 ? newest[0].Key + "|" + newest[0].LastSeen : "");
		if (leadViewCache != null && signature == leadViewSignature)
		{
			return leadViewCache;
		}
		string countryCode = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		leadViewCache = MapsDb.QueryAllPlaces("").Select(row => new LeadViewRow
		{
			Row = row,
			PhoneKey = string.IsNullOrWhiteSpace(row.Phone) ? "" : PhoneNormalizer.Normalize(row.Phone, countryCode, autoPrefix),
			City = LeadCity(row.Address)
		}).ToList();
		leadViewSignature = signature;
		return leadViewCache;
	}

	/// <summary>The city part of a Google Maps address ("…, Al Olaya, Riyadh 12211, Saudi Arabia" → "Riyadh"); a guess, used for suggestions only.</summary>
	internal static string LeadCity(string address)
	{
		string[] parts = (address ?? "").Split(new[] { ',', '،' }, StringSplitOptions.RemoveEmptyEntries).Select(part => part.Trim()).Where(part => part.Length > 0).ToArray();
		if (parts.Length == 0)
		{
			return "";
		}
		string candidate = parts.Length >= 2 ? parts[parts.Length - 2] : parts[0];
		string clean = new string(candidate.Where(c => !char.IsDigit(c)).ToArray()).Trim(' ', '-', '.');
		if (clean.Length == 0 && parts.Length >= 3)
		{
			clean = new string(parts[parts.Length - 3].Where(c => !char.IsDigit(c)).ToArray()).Trim(' ', '-', '.');
		}
		return clean.Length > 40 ? "" : clean;
	}

	private static bool Has(string value, string term)
	{
		return term.Length == 0 || (value ?? "").IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
	}

	private static double LeadNumber(string value)
	{
		return double.TryParse((value ?? "").Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0;
	}

	/// <summary>The leads that match a view's filter, in its sort order.</summary>
	private List<LeadViewRow> LeadViewFiltered(JObject filter, out HashSet<string> messaged)
	{
		filter = filter ?? new JObject();
		string q = (filter.Value<string>("q") ?? "").Trim();
		string category = (filter.Value<string>("category") ?? "").Trim();
		string city = (filter.Value<string>("city") ?? "").Trim();
		string contacted = filter.Value<string>("contacted") ?? "";
		bool phoneOnly = filter.Value<bool?>("phone") ?? false;
		double minRating = filter.Value<double?>("rating") ?? 0;
		string sort = filter.Value<string>("sort") ?? "";
		HashSet<string> sent = contacted.Length > 0 ? MessagedNumbers() : new HashSet<string>(StringComparer.Ordinal);
		messaged = sent;
		IEnumerable<LeadViewRow> rows = LeadViewAll().Where(item =>
		{
			MapsPlaceRow row = item.Row;
			if (q.Length > 0 && !(Has(row.Title, q) || Has(row.Category, q) || Has(row.Address, q) || Has(row.Phone, q) || Has(row.Website, q) || Has(row.Emails, q)))
			{
				return false;
			}
			if (category.Length > 0 && !string.Equals((row.Category ?? "").Trim(), category, StringComparison.CurrentCultureIgnoreCase))
			{
				return false;
			}
			if (city.Length > 0 && !Has(row.Address, city))
			{
				return false;
			}
			if (phoneOnly && item.PhoneKey.Length == 0 && string.IsNullOrWhiteSpace(row.Phone))
			{
				return false;
			}
			if (minRating > 0 && LeadNumber(row.Rating) < minRating)
			{
				return false;
			}
			if (contacted.Length > 0)
			{
				// "Not contacted" means a lead that can still be messaged: it has a number and is not in the sent history.
				bool hasPhone = !string.IsNullOrWhiteSpace(row.Phone);
				bool was = hasPhone && WasMessaged(sent, row.Phone, item.PhoneKey);
				if (contacted == "no" ? (was || !hasPhone) : !was)
				{
					return false;
				}
			}
			return true;
		});
		switch (sort)
		{
		case "name":
			rows = rows.OrderBy(item => item.Row.Title ?? "", StringComparer.CurrentCultureIgnoreCase);
			break;
		case "rating":
			rows = rows.OrderByDescending(item => LeadNumber(item.Row.Rating)).ThenByDescending(item => LeadNumber(item.Row.ReviewCount));
			break;
		case "reviews":
			rows = rows.OrderByDescending(item => LeadNumber(item.Row.ReviewCount));
			break;
		default:
			rows = rows.OrderByDescending(item => item.Row.LastSeen ?? "", StringComparer.Ordinal).ThenBy(item => item.Row.Title ?? "", StringComparer.CurrentCultureIgnoreCase);
			break;
		}
		return rows.ToList();
	}

	private object LeadsViewRows(JObject payload)
	{
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = Math.Min(500, Math.Max(1, payload.Value<int?>("limit") ?? 200));
		List<LeadViewRow> rows = LeadViewFiltered(payload["filter"] as JObject, out HashSet<string> messaged);
		bool known = messaged.Count > 0;
		if (!known)
		{
			messaged = MessagedNumbers();
		}
		return new
		{
			total = rows.Count,
			offset,
			rows = rows.Skip(offset).Take(limit).Select(item => new
			{
				key = item.Row.Key,
				title = item.Row.Title,
				category = item.Row.Category,
				address = item.Row.Address,
				phone = item.Row.Phone,
				// 1.0.19 (engine): landline / service / invalid badges in the leads list.
				phoneKind = MapsPhoneKind(item.Row.Phone),
				website = item.Row.Website,
				emails = item.Row.Emails,
				rating = item.Row.Rating,
				reviews = item.Row.ReviewCount,
				latitude = item.Row.Latitude,
				longitude = item.Row.Longitude,
				link = item.Row.Link,
				placeId = item.Row.PlaceId,
				firstSeen = item.Row.FirstSeen,
				lastSeen = item.Row.LastSeen,
				seenRuns = item.Row.SeenRuns,
				contacted = !string.IsNullOrWhiteSpace(item.Row.Phone) && WasMessaged(messaged, item.Row.Phone, item.PhoneKey)
			}).ToList()
		};
	}

	private object LeadsViewFacets()
	{
		List<LeadViewRow> all = LeadViewAll();
		return new
		{
			categories = all.Select(item => (item.Row.Category ?? "").Trim()).Where(value => value.Length > 0)
				.GroupBy(value => value, StringComparer.CurrentCultureIgnoreCase).OrderByDescending(group => group.Count()).Take(80)
				.Select(group => new { name = group.First(), count = group.Count() }).ToList(),
			cities = all.Select(item => item.City).Where(value => value.Length > 1)
				.GroupBy(value => value, StringComparer.CurrentCultureIgnoreCase).OrderByDescending(group => group.Count()).Take(80)
				.Select(group => new { name = group.First(), count = group.Count() }).ToList()
		};
	}

	private WebCommandResult LeadsViewExport(JObject payload)
	{
		List<MapsPlaceRow> rows = LeadViewFiltered(payload["filter"] as JObject, out HashSet<string> _).Select(item => item.Row).ToList();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads to export yet.", "لا توجد نتائج للتصدير بعد."));
		}
		string name = (payload.Value<string>("name") ?? "").Trim();
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = MapsJobRules.Text("Export Google Maps leads", "تصدير عملاء خرائط Google"),
			Filter = MapsJobRules.Text("CSV file (Excel) (*.csv)|*.csv", "ملف CSV (Excel) (*.csv)|*.csv"),
			FileName = (name.Length > 0 ? MapsSafeFileName(name, 80) + " " + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : MapsExportName("", "")) + ".csv",
			OverwritePrompt = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", count = 0 } };
			}
			using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
			{
				writer.WriteLine(string.Join(",", (Strings.IsRTL() ? MapsExportHeadersArabic : MapsExportHeaders).Select(CsvEscape)));
				foreach (MapsPlaceRow row in rows)
				{
					writer.WriteLine(string.Join(",", MapsExportCells(row).Select(MapsCsvCell).Select(CsvEscape)));
				}
			}
			return new WebCommandResult { Data = new { cancelled = false, path = dialog.FileName, count = rows.Count } };
		}
	}

	// 1.0.24 (P1): same planner and store as the Maps import preview (E.164 dedup, saved names kept).
	private WebCommandResult LeadsViewToContacts(JObject payload)
	{
		return LeadsImportDirect(new JObject { ["filter"] = payload["filter"] as JObject ?? new JObject() });
	}
}
