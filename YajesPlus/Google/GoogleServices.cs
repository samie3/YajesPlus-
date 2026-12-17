using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Google;

public sealed class GoogleSaveSummary
{
	public int Total { get; set; }

	public int Added { get; set; }

	public int AlreadyInGoogle { get; set; }

	public int Duplicates { get; set; }

	public int NoNumber { get; set; }

	public int Failed { get; set; }

	public string Label { get; set; } = GoogleConfig.ContactLabel;
}

public sealed class GoogleEventInput
{
	public string Title { get; set; } = "";

	public string Description { get; set; } = "";

	/// <summary>Local wall-clock start (no zone); the zone is the user's Google Calendar zone.</summary>
	public DateTime Start { get; set; }

	public int Minutes { get; set; } = 30;

	/// <summary>Optional RRULE without the "RRULE:" prefix.</summary>
	public string Recurrence { get; set; } = "";

	public int ReminderMinutes { get; set; } = 10;
}

public sealed class GoogleSheetResult
{
	public string Id { get; set; } = "";

	public string Url { get; set; } = "";

	public int Rows { get; set; }
}

/// <summary>People, Calendar and Sheets calls built on <see cref="GoogleClient"/>.</summary>
public sealed class GoogleServices
{
	public const int ContactBatchSize = 200;

	public const int SheetWriteChunk = 2000;

	private readonly GoogleClient client;

	public GoogleServices(GoogleClient client)
	{
		this.client = client ?? throw new ArgumentNullException(nameof(client));
	}

	public Func<TimeSpan, Task> Delay { get; set; } = span => Task.Delay(span);

	// ----- Contacts --------------------------------------------------------------------------

	public async Task<List<GoogleContactInput>> ListContactsAsync(int max = 50000)
	{
		List<GoogleContactInput> list = new List<GoogleContactInput>();
		string pageToken = "";
		do
		{
			string url = GoogleConfig.PeopleApi + "people/me/connections?personFields=names,phoneNumbers,organizations,emailAddresses&pageSize=1000&sortOrder=FIRST_NAME_ASCENDING"
				+ (pageToken.Length > 0 ? "&pageToken=" + Uri.EscapeDataString(pageToken) : "");
			JObject page = await client.SendAsync(HttpMethod.Get, url).ConfigureAwait(false);
			foreach (JObject person in (page["connections"] as JArray ?? new JArray()).OfType<JObject>())
			{
				string name = (person["names"] as JArray)?.First?.Value<string>("displayName") ?? "";
				string org = (person["organizations"] as JArray)?.First?.Value<string>("name") ?? "";
				string email = (person["emailAddresses"] as JArray)?.First?.Value<string>("value") ?? "";
				foreach (JObject phone in (person["phoneNumbers"] as JArray ?? new JArray()).OfType<JObject>())
				{
					string value = phone.Value<string>("canonicalForm") ?? phone.Value<string>("value") ?? "";
					if (value.Length > 0)
					{
						list.Add(new GoogleContactInput { Name = name, Phone = value, Organization = org, Email = email });
					}
				}
			}
			pageToken = page.Value<string>("nextPageToken") ?? "";
		}
		while (pageToken.Length > 0 && list.Count < max);
		return list;
	}

	public async Task<string> EnsureLabelAsync()
	{
		JObject groups = await client.SendAsync(HttpMethod.Get, GoogleConfig.PeopleApi + "contactGroups?pageSize=1000&groupFields=name,groupType").ConfigureAwait(false);
		foreach (JObject group in (groups["contactGroups"] as JArray ?? new JArray()).OfType<JObject>())
		{
			if (string.Equals(group.Value<string>("groupType"), "USER_CONTACT_GROUP", StringComparison.Ordinal)
				&& string.Equals((group.Value<string>("name") ?? "").Trim(), GoogleConfig.ContactLabel, StringComparison.OrdinalIgnoreCase))
			{
				return group.Value<string>("resourceName");
			}
		}
		JObject created = await client.SendAsync(HttpMethod.Post, GoogleConfig.PeopleApi + "contactGroups",
			new JObject { ["contactGroup"] = new JObject { ["name"] = GoogleConfig.ContactLabel } }).ConfigureAwait(false);
		return created.Value<string>("resourceName");
	}

	public static JObject PersonJson(GoogleContactInput row, string labelResource)
	{
		JObject person = new JObject
		{
			["phoneNumbers"] = new JArray(new JObject { ["value"] = GooglePhones.ForGoogle(row.Phone), ["type"] = "mobile" })
		};
		if (!string.IsNullOrWhiteSpace(row.Name))
		{
			person["names"] = new JArray(new JObject { ["unstructuredName"] = row.Name.Trim() });
		}
		if (!string.IsNullOrWhiteSpace(row.Organization))
		{
			person["organizations"] = new JArray(new JObject { ["name"] = row.Organization.Trim() });
		}
		if (!string.IsNullOrWhiteSpace(row.Email))
		{
			person["emailAddresses"] = new JArray(new JObject { ["value"] = row.Email.Trim() });
		}
		if (!string.IsNullOrWhiteSpace(row.Note))
		{
			person["biographies"] = new JArray(new JObject { ["value"] = row.Note.Trim(), ["contentType"] = "TEXT_PLAIN" });
		}
		if (!string.IsNullOrEmpty(labelResource))
		{
			person["memberships"] = new JArray(new JObject { ["contactGroupMembership"] = new JObject { ["contactGroupResourceName"] = labelResource } });
		}
		return person;
	}

	/// <summary>Saves numbers that are not in Google yet, 200 per request, all under the "Yajes Plus" label.</summary>
	public async Task<GoogleSaveSummary> SaveContactsAsync(IList<GoogleContactInput> rows, Action<int, int> progress = null)
	{
		List<GoogleContactInput> existing = await ListContactsAsync().ConfigureAwait(false);
		GoogleDedupeResult plan = GoogleDedupe.Plan(rows, existing.Select(item => item.Phone));
		GoogleSaveSummary summary = new GoogleSaveSummary
		{
			Total = rows?.Count ?? 0,
			AlreadyInGoogle = plan.AlreadyInGoogle,
			Duplicates = plan.DuplicatesInList,
			NoNumber = plan.NoNumber
		};
		if (plan.ToCreate.Count == 0)
		{
			return summary;
		}
		string label = await EnsureLabelAsync().ConfigureAwait(false);
		List<List<GoogleContactInput>> batches = GoogleChunks.Split(plan.ToCreate, ContactBatchSize);
		int done = 0;
		foreach (List<GoogleContactInput> batch in batches)
		{
			JObject body = new JObject
			{
				["contacts"] = new JArray(batch.Select(row => new JObject { ["contactPerson"] = PersonJson(row, label) })),
				["readMask"] = "names"
			};
			try
			{
				JObject response = await client.SendAsync(HttpMethod.Post, GoogleConfig.PeopleApi + "people:batchCreateContacts", body).ConfigureAwait(false);
				int created = (response["createdPeople"] as JArray)?.Count ?? batch.Count;
				summary.Added += created;
				summary.Failed += batch.Count - created;
			}
			catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.Unknown || ex.Kind == GoogleErrorKind.Busy)
			{
				summary.Failed += batch.Count;
			}
			done += batch.Count;
			progress?.Invoke(done, plan.ToCreate.Count);
			if (done < plan.ToCreate.Count)
			{
				// People API asks for sequential, spaced writes for one user.
				await Delay(TimeSpan.FromMilliseconds(1200)).ConfigureAwait(false);
			}
		}
		return summary;
	}

	// ----- Calendar --------------------------------------------------------------------------

	public async Task<string> CalendarTimeZoneAsync()
	{
		JObject calendar = await client.SendAsync(HttpMethod.Get, GoogleConfig.CalendarApi + "calendars/primary").ConfigureAwait(false);
		return calendar.Value<string>("timeZone") ?? "UTC";
	}

	public static JObject EventJson(GoogleEventInput input, string timeZone)
	{
		string Format(DateTime value) => value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
		JObject json = new JObject
		{
			["summary"] = input.Title ?? "",
			["description"] = input.Description ?? "",
			["start"] = new JObject { ["dateTime"] = Format(input.Start), ["timeZone"] = timeZone },
			["end"] = new JObject { ["dateTime"] = Format(input.Start.AddMinutes(Math.Max(5, input.Minutes))), ["timeZone"] = timeZone },
			["reminders"] = new JObject
			{
				["useDefault"] = false,
				["overrides"] = new JArray(new JObject { ["method"] = "popup", ["minutes"] = Math.Max(0, input.ReminderMinutes) })
			},
			["source"] = new JObject { ["title"] = "Yajes Plus", ["url"] = "https://samie3.github.io/YajesPlus-/" }
		};
		if (!string.IsNullOrWhiteSpace(input.Recurrence))
		{
			json["recurrence"] = new JArray("RRULE:" + input.Recurrence);
		}
		return json;
	}

	/// <summary>Creates the event, or updates it when <paramref name="eventId"/> still exists. Returns (id, link).</summary>
	public async Task<(string Id, string Link)> UpsertEventAsync(GoogleEventInput input, string eventId = "")
	{
		string zone = await CalendarTimeZoneAsync().ConfigureAwait(false);
		JObject body = EventJson(input, zone);
		JObject result = null;
		if (!string.IsNullOrWhiteSpace(eventId))
		{
			try
			{
				if (string.IsNullOrWhiteSpace(input.Recurrence))
				{
					body["recurrence"] = new JArray();
				}
				result = await client.SendAsync(new HttpMethod("PUT"), GoogleConfig.CalendarApi + "calendars/primary/events/" + Uri.EscapeDataString(eventId), body).ConfigureAwait(false);
				if (string.Equals(result.Value<string>("status"), "cancelled", StringComparison.Ordinal))
				{
					result = null;
				}
			}
			catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.NotFound)
			{
				result = null;
			}
		}
		if (result == null)
		{
			body.Remove("recurrence");
			if (!string.IsNullOrWhiteSpace(input.Recurrence))
			{
				body["recurrence"] = new JArray("RRULE:" + input.Recurrence);
			}
			result = await client.SendAsync(HttpMethod.Post, GoogleConfig.CalendarApi + "calendars/primary/events", body).ConfigureAwait(false);
		}
		return (result.Value<string>("id") ?? "", result.Value<string>("htmlLink") ?? "");
	}

	public async Task DeleteEventAsync(string eventId)
	{
		if (string.IsNullOrWhiteSpace(eventId))
		{
			return;
		}
		try
		{
			await client.SendAsync(HttpMethod.Delete, GoogleConfig.CalendarApi + "calendars/primary/events/" + Uri.EscapeDataString(eventId)).ConfigureAwait(false);
		}
		catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.NotFound)
		{
		}
	}

	/// <summary>Broadcast schedule (once/daily/weekly; days 0=Sunday..6=Saturday) to an RRULE.</summary>
	public static string Recurrence(string mode, IEnumerable<int> days)
	{
		switch ((mode ?? "").ToLowerInvariant())
		{
		case "daily":
			return "FREQ=DAILY";
		case "weekly":
			string[] names = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };
			List<string> picked = (days ?? Enumerable.Empty<int>()).Where(day => day >= 0 && day <= 6).Distinct().OrderBy(day => day).Select(day => names[day]).ToList();
			return picked.Count == 0 ? "FREQ=WEEKLY" : "FREQ=WEEKLY;BYDAY=" + string.Join(",", picked);
		default:
			return "";
		}
	}

	// ----- Sheets ----------------------------------------------------------------------------

	public static string ColumnName(int index)
	{
		string name = "";
		index++;
		while (index > 0)
		{
			int rem = (index - 1) % 26;
			name = (char)('A' + rem) + name;
			index = (index - 1) / 26;
		}
		return name;
	}

	/// <summary>New spreadsheet in the user's Drive (drive.file scope: the app only sees files it created).</summary>
	public async Task<GoogleSheetResult> CreateSheetAsync(string title, string tabTitle, IList<string> header, IList<IList<string>> rows, bool rightToLeft)
	{
		int columns = Math.Max(1, header.Count);
		JObject created = await client.SendAsync(HttpMethod.Post, GoogleConfig.SheetsApi + "spreadsheets", new JObject
		{
			["properties"] = new JObject { ["title"] = title },
			["sheets"] = new JArray(new JObject
			{
				["properties"] = new JObject
				{
					["title"] = tabTitle,
					["rightToLeft"] = rightToLeft,
					["gridProperties"] = new JObject { ["rowCount"] = Math.Max(2, rows.Count + 1), ["columnCount"] = columns, ["frozenRowCount"] = 1 }
				}
			})
		}).ConfigureAwait(false);
		string id = created.Value<string>("spreadsheetId") ?? "";
		string url = created.Value<string>("spreadsheetUrl") ?? ("https://docs.google.com/spreadsheets/d/" + id);
		int sheetId = created["sheets"]?.First?["properties"]?.Value<int?>("sheetId") ?? 0;
		List<IList<string>> all = new List<IList<string>> { header };
		all.AddRange(rows);
		int written = 0;
		foreach (List<IList<string>> chunk in GoogleChunks.Split(all, SheetWriteChunk))
		{
			string range = "'" + tabTitle.Replace("'", "''") + "'!A" + (written + 1);
			JObject values = new JObject
			{
				["range"] = range,
				["majorDimension"] = "ROWS",
				["values"] = new JArray(chunk.Select(row => new JArray(row.Select(cell => cell ?? ""))))
			};
			await client.SendAsync(new HttpMethod("PUT"), GoogleConfig.SheetsApi + "spreadsheets/" + id + "/values/" + Uri.EscapeDataString(range) + "?valueInputOption=RAW", values).ConfigureAwait(false);
			written += chunk.Count;
		}
		try
		{
			await client.SendAsync(HttpMethod.Post, GoogleConfig.SheetsApi + "spreadsheets/" + id + ":batchUpdate", new JObject
			{
				["requests"] = new JArray(
					new JObject
					{
						["repeatCell"] = new JObject
						{
							["range"] = new JObject { ["sheetId"] = sheetId, ["startRowIndex"] = 0, ["endRowIndex"] = 1 },
							["cell"] = new JObject { ["userEnteredFormat"] = new JObject { ["textFormat"] = new JObject { ["bold"] = true }, ["backgroundColor"] = new JObject { ["red"] = 0.93, ["green"] = 0.94, ["blue"] = 0.97 } } },
							["fields"] = "userEnteredFormat(textFormat,backgroundColor)"
						}
					},
					new JObject
					{
						["autoResizeDimensions"] = new JObject { ["dimensions"] = new JObject { ["sheetId"] = sheetId, ["dimension"] = "COLUMNS", ["startIndex"] = 0, ["endIndex"] = columns } }
					})
			}).ConfigureAwait(false);
		}
		catch (GoogleException)
		{
			// Formatting is cosmetic; the data is already there.
		}
		return new GoogleSheetResult { Id = id, Url = url, Rows = rows.Count };
	}
}
