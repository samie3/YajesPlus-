using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Google;
using YajesPlus.GoogleMaps;

namespace YajesPlus;

/// <summary>Connect Google: sign-in, Contacts, Calendar and Sheets, driven from the Web UI ("google." commands).</summary>
public partial class YajesForm
{
	private static readonly bool googleCommandsRegistered = RegisterToolCommands("google.", (form, type, payload) => form.ExecuteGoogleCommand(type, payload));

	private static readonly byte[] GoogleEntropy = Encoding.UTF8.GetBytes("YajesPlus.Google.v1");

	private GoogleClient googleClient;

	private CancellationTokenSource googleSignIn;

	private bool googleWorking;

	private static bool GoogleArabic()
	{
		return Strings.IsRTL();
	}

	private static string GoogleText(string en, string ar)
	{
		return GoogleArabic() ? ar : en;
	}

	private GoogleClient Google
	{
		get
		{
			if (googleClient == null)
			{
				string path = Path.Combine(Config.GetSysFolderPath(), "google.dat");
				GoogleTokenStore store = new GoogleTokenStore(path,
					data => ProtectedData.Protect(data, GoogleEntropy, DataProtectionScope.CurrentUser),
					data => ProtectedData.Unprotect(data, GoogleEntropy, DataProtectionScope.CurrentUser));
				googleClient = new GoogleClient(store, GoogleArabic)
				{
					BrowserReturned = () =>
					{
						if (!IsDisposed && IsHandleCreated)
						{
							BeginInvoke(new Action(BringAppToFront));
						}
					}
				};
			}
			return googleClient;
		}
	}

	private GoogleServices GoogleApi => new GoogleServices(Google);

	private WebCommandResult ExecuteGoogleCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "google.status":
			return new WebCommandResult { Data = GoogleStatus() };
		case "google.connect":
			return new WebCommandResult { Async = () => GoogleConnectAsync() };
		case "google.cancel":
			googleSignIn?.Cancel();
			return new WebCommandResult { Data = new { ok = true } };
		case "google.disconnect":
			return new WebCommandResult { Async = () => GoogleDisconnectAsync() };
		case "google.contacts-save":
			return GoogleSaveContacts(payload);
		case "google.contacts-import":
			return new WebCommandResult { Async = () => GoogleImportContactsAsync() };
		case "google.followup":
			return GoogleFollowUp(payload);
		case "google.sheets-export":
			return GoogleExportSheet(payload);
		case "google.open":
			GoogleOpenUrl(payload.Value<string>("url") ?? "");
			return new WebCommandResult { Data = new { ok = true } };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object GoogleStatus()
	{
		GoogleTokens tokens = Google.Current;
		return new
		{
			available = GoogleConfig.Available,
			connected = tokens != null && !tokens.NeedsReconnect,
			needsReconnect = tokens != null && tokens.NeedsReconnect,
			connecting = googleSignIn != null,
			email = tokens?.Email ?? "",
			name = tokens?.Name ?? "",
			connectedAt = tokens == null ? "" : tokens.ConnectedAtUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
			contacts = tokens != null && tokens.HasScope(GoogleConfig.ScopeContacts),
			contactsRead = tokens != null && tokens.Covers(GoogleConfig.ScopeContactsRead),
			calendar = tokens != null && tokens.HasScope(GoogleConfig.ScopeCalendar),
			sheets = tokens != null && tokens.HasScope(GoogleConfig.ScopeSheets),
			// 1.0.18: Contacts and Calendar are asked the first time they are used, not at connect.
			incremental = true,
			privacyUrl = AppLinks.Terms(Strings.IsRTL())
		};
	}

	private void PushGoogleStatus()
	{
		if (webShell == null || !webShell.IsReady || IsDisposed)
		{
			return;
		}
		webShell.PostObject(new { type = "google", status = GoogleStatus() });
	}

	/// <summary>Runs one Google job at a time and turns an expired grant into a "Reconnect Google" state.
	/// <paramref name="scope"/>: the permission the job needs; when the grant does not have it yet, Google is asked for
	/// it first (1.0.18 incremental authorization), then the job runs.</summary>
	private async Task<object> GoogleRun(Func<Task<object>> work, string scope = null)
	{
		if (googleWorking)
		{
			throw new InvalidOperationException(GoogleText("Google is still working on the last request. Wait a moment.", "ما زالت Google تعالج الطلب السابق. انتظر لحظة."));
		}
		if (!Google.Connected)
		{
			throw new GoogleException(GoogleErrorKind.NotConnected, GoogleArabic());
		}
		googleWorking = true;
		try
		{
			await GoogleEnsureScopeAsync(scope);
			return await work();
		}
		catch (GoogleException ex)
		{
			Utils.LogError("Google", new Exception(ex.Kind + " " + ex.Detail));
			if (ex.Kind == GoogleErrorKind.Reconnect || ex.Kind == GoogleErrorKind.MissingPermission)
			{
				PushGoogleStatus();
			}
			throw;
		}
		finally
		{
			googleWorking = false;
		}
	}

	private async Task<object> GoogleConnectAsync()
	{
		if (!GoogleConfig.Available)
		{
			throw new InvalidOperationException(GoogleText("Connect Google isn't available in this copy of Yajes Plus. Install the latest version.", "ربط Google غير متاح في هذه النسخة من ياجس بلس. ثبّت أحدث إصدار."));
		}
		if (googleSignIn != null)
		{
			throw new InvalidOperationException(GoogleText("Google sign-in is already open in your browser.", "صفحة تسجيل الدخول إلى Google مفتوحة في المتصفح."));
		}
		googleSignIn = new CancellationTokenSource();
		string hint = Google.Current?.Email ?? "";
		PushGoogleStatus();
		try
		{
			await Google.SignInAsync(url => BeginInvoke(new Action(() => GoogleLaunch(url))), googleSignIn.Token, hint);
			// The browser tab says it closes itself; bring the app back to the front so the user sees the result.
			BeginInvoke(new Action(BringAppToFront));
			return new { connected = true, status = GoogleStatus() };
		}
		catch (GoogleException ex)
		{
			Utils.LogError("Google sign-in", new Exception(ex.Kind + " " + ex.Detail));
			if (ex.Kind != GoogleErrorKind.Cancelled)
			{
				// The browser page only says "return to Yajes Plus"; the details are in the app.
				BeginInvoke(new Action(BringAppToFront));
			}
			if (ex.Kind == GoogleErrorKind.Cancelled)
			{
				return new { connected = false, cancelled = true, status = GoogleStatus() };
			}
			if (ex.Kind == GoogleErrorKind.StillInReview)
			{
				// Not an error for the user: the app is waiting for Google's review (or they pressed Cancel).
				return new { connected = false, review = true, message = ex.Message, status = GoogleStatus() };
			}
			throw;
		}
		finally
		{
			googleSignIn.Dispose();
			googleSignIn = null;
			PushGoogleStatus();
		}
	}

	/// <summary>1.0.18: asks Google for one more permission (Contacts or Calendar) the first time a feature needs it.
	/// The browser opens Google's page for just that permission; the grant keeps what was allowed before.</summary>
	private async Task GoogleEnsureScopeAsync(string scope)
	{
		GoogleTokens current = Google.Current;
		if (string.IsNullOrEmpty(scope) || current == null || current.Covers(scope))
		{
			return;
		}
		if (googleSignIn != null)
		{
			throw new InvalidOperationException(GoogleText("Google sign-in is already open in your browser.", "صفحة تسجيل الدخول إلى Google مفتوحة في المتصفح."));
		}
		googleSignIn = new CancellationTokenSource();
		PushGoogleStatus();
		GooglePostConsent(scope);
		try
		{
			await Google.SignInAsync(url => BeginInvoke(new Action(() => GoogleLaunch(url))), googleSignIn.Token, current.Email ?? "", scope);
		}
		finally
		{
			BeginInvoke(new Action(BringAppToFront));
			googleSignIn.Dispose();
			googleSignIn = null;
			PushGoogleStatus();
		}
		if (!(Google.Current?.Covers(scope) ?? false))
		{
			// The box for this permission was left unticked on Google's page.
			throw new GoogleException(GoogleErrorKind.MissingPermission, GoogleArabic(), scope);
		}
	}

	private void GooglePostConsent(string scope)
	{
		if (webShell == null || !webShell.IsReady || IsDisposed)
		{
			return;
		}
		string feature = scope == GoogleConfig.ScopeCalendar ? "calendar" : "contacts";
		webShell.PostObject(new { type = "google", consent = new { feature } });
	}

	private async Task<object> GoogleDisconnectAsync()
	{
		googleSignIn?.Cancel();
		await Google.DisconnectAsync();
		PushGoogleStatus();
		return new { status = GoogleStatus() };
	}

	private static void GoogleLaunch(string url)
	{
		Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
	}

	private static void GoogleOpenUrl(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return;
		}
		string host = uri.Host.ToLowerInvariant();
		string[] allowed = { new Uri(AppLinks.Site).Host, new Uri(AppLinks.TermsEnglish).Host, new Uri(AppLinks.TermsArabic).Host, "docs.google.com", "calendar.google.com", "contacts.google.com", "myaccount.google.com", "www.google.com" };
		if (allowed.Contains(host))
		{
			GoogleLaunch(uri.AbsoluteUri);
		}
	}

	// ----- Sources ---------------------------------------------------------------------------

	private List<GoogleContactInput> GoogleGridContacts()
	{
		List<GoogleContactInput> rows = new List<GoogleContactInput>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			rows.Add(new GoogleContactInput
			{
				Phone = Convert.ToString(row.Cells[0].Value) ?? "",
				Name = gridTargets.Columns.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "").Trim() : ""
			});
		}
		return rows;
	}

	private List<MapsPlaceRow> GoogleLeadRows(JObject payload)
	{
		return MapsDb.QueryAllPlaces(payload.Value<string>("q") ?? "", payload.Value<string>("jobId") ?? "").ToList();
	}

	private List<GoogleContactInput> GoogleLeadContacts(JObject payload)
	{
		return GoogleLeadRows(payload).Select(row => new GoogleContactInput
		{
			Name = row.Title ?? "",
			Phone = row.Phone ?? "",
			Organization = row.Title ?? "",
			Email = (row.Emails ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "",
			Note = string.Join(" · ", new[] { row.Category, row.Address, row.Website }.Where(part => !string.IsNullOrWhiteSpace(part)))
		}).ToList();
	}

	// ----- Contacts --------------------------------------------------------------------------

	private WebCommandResult GoogleSaveContacts(JObject payload)
	{
		string source = payload.Value<string>("source") == "leads" ? "leads" : "contacts";
		List<GoogleContactInput> rows = source == "leads" ? GoogleLeadContacts(payload) : GoogleGridContacts();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(source == "leads"
				? GoogleText("There are no leads to save yet.", "لا توجد نتائج لحفظها بعد.")
				: GoogleText("Your contact list is empty. Add numbers first.", "قائمة جهات الاتصال فاضية. أضف أرقام أولًا."));
		}
		return new WebCommandResult
		{
			Async = () => GoogleRun(async () =>
			{
				GoogleSaveSummary summary = await GoogleApi.SaveContactsAsync(rows, (done, total) => BeginInvoke(new Action(() => GoogleProgress("contacts", done, total))));
				return new
				{
					total = summary.Total,
					added = summary.Added,
					already = summary.AlreadyInGoogle,
					duplicates = summary.Duplicates,
					noNumber = summary.NoNumber,
					failed = summary.Failed,
					label = summary.Label,
					url = "https://contacts.google.com/"
				};
			}, GoogleConfig.ScopeContacts)
		};
	}

	private void GoogleProgress(string job, int done, int total)
	{
		if (webShell == null || !webShell.IsReady)
		{
			return;
		}
		webShell.PostObject(new { type = "google", progress = new { job, done, total } });
	}

	private async Task<object> GoogleImportContactsAsync()
	{
		return await GoogleRun(async () =>
		{
			List<GoogleContactInput> fromGoogle = await GoogleApi.ListContactsAsync();
			// Back on the UI thread here (no ConfigureAwait), so the grid can be touched.
			HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
			foreach (GoogleContactInput row in GoogleGridContacts())
			{
				string key = GooglePhones.Key(row.Phone);
				if (key.Length > 0)
				{
					existing.Add(key);
				}
			}
			int room = Math.Max(0, GoogleSyncMaxRows - ContactRowCount());
			int already = 0;
			int full = 0;
			List<GoogleContactInput> toAdd = new List<GoogleContactInput>();
			foreach (GoogleContactInput row in fromGoogle)
			{
				string key = GooglePhones.Key(row.Phone);
				if (key.Length == 0)
				{
					continue;
				}
				if (!existing.Add(key))
				{
					already++;
					continue;
				}
				if (toAdd.Count >= room)
				{
					full++;
					continue;
				}
				toAdd.Add(row);
			}
			if (toAdd.Count > 0)
			{
				gridTargets.SuspendLayout();
				try
				{
					int last = gridTargets.Rows.Add(toAdd.Count);
					int start = last - toAdd.Count + 1;
					for (int index = 0; index < toAdd.Count; index++)
					{
						DataGridViewRow gridRow = gridTargets.Rows[start + index];
						gridRow.Cells[0].Value = GooglePhones.Digits(toAdd[index].Phone);
						if (gridTargets.Columns.Count > 1)
						{
							gridRow.Cells[1].Value = toAdd[index].Name;
						}
					}
				}
				finally
				{
					gridTargets.ResumeLayout();
				}
			}
			RefreshMainScreens();
			PushWebState();
			return new { found = fromGoogle.Count, added = toAdd.Count, already, full, count = ContactRowCount() };
		}, GoogleConfig.ScopeContactsRead);
	}

	// ----- Calendar --------------------------------------------------------------------------

	private WebCommandResult GoogleFollowUp(JObject payload)
	{
		string name = (payload.Value<string>("name") ?? "").Trim();
		string phone = (payload.Value<string>("phone") ?? "").Trim();
		string note = (payload.Value<string>("note") ?? "").Trim();
		if (!DateTime.TryParseExact((payload.Value<string>("date") ?? "") + " " + (payload.Value<string>("time") ?? ""), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime when))
		{
			throw new InvalidOperationException(GoogleText("Pick a date and time for the reminder.", "اختر تاريخ ووقت للتذكير."));
		}
		string who = name.Length > 0 ? name : phone;
		string digits = GooglePhones.Digits(phone);
		StringBuilder description = new StringBuilder();
		if (phone.Length > 0)
		{
			description.AppendLine(GoogleText("Phone: ", "الجوال: ") + phone);
			if (digits.Length >= 8)
			{
				description.AppendLine("WhatsApp: https://wa.me/" + digits);
			}
		}
		if (note.Length > 0)
		{
			description.AppendLine().AppendLine(note);
		}
		description.AppendLine().Append(GoogleText("Added from Yajes Plus.", "أُضيف من ياجس بلس."));
		GoogleEventInput input = new GoogleEventInput
		{
			Title = GoogleText("Follow up: ", "متابعة: ") + who,
			Description = description.ToString(),
			Start = when,
			Minutes = 15,
			ReminderMinutes = 10
		};
		return new WebCommandResult
		{
			Async = () => GoogleRun(async () =>
			{
				var created = await GoogleApi.UpsertEventAsync(input);
				return new { id = created.Id, link = created.Link };
			}, GoogleConfig.ScopeCalendar)
		};
	}

	private GoogleEventInput GoogleCampaignEvent(BroadcastCampaign campaign)
	{
		BroadcastSchedule schedule = campaign.Schedule ?? new BroadcastSchedule();
		string mode = BroadcastNormalizeMode(schedule.Mode);
		DateTime start;
		if (mode == "once")
		{
			start = BroadcastOnceDateTime(schedule);
		}
		else if (!DateTime.TryParseExact(campaign.NextRun ?? "", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out start))
		{
			start = BroadcastCombine(schedule, DateTime.Today);
		}
		if (start == DateTime.MinValue)
		{
			return null;
		}
		string message = (campaign.Message ?? "").Trim();
		if (message.Length > 400)
		{
			message = message.Substring(0, 400) + "…";
		}
		int targets = string.Equals(campaign.Kind, "status", StringComparison.Ordinal) ? 0 : campaign.Targets.Count;
		string description = GoogleText("WhatsApp campaign from Yajes Plus", "حملة واتساب من ياجس بلس")
			+ (targets > 0 ? "\n" + GoogleText("Recipients: ", "المستلمون: ") + targets.ToString(CultureInfo.InvariantCulture) : "")
			+ (message.Length > 0 ? "\n\n" + message : "")
			+ "\n\n" + GoogleText("Keep the PC on and WhatsApp connected so the campaign can run.", "أبقِ الجهاز يعمل وواتساب متصلًا لتعمل الحملة.");
		return new GoogleEventInput
		{
			Title = GoogleText("Campaign: ", "حملة: ") + campaign.Name,
			Description = description,
			Start = start,
			Minutes = 30,
			Recurrence = GoogleServices.Recurrence(mode, schedule.Days),
			ReminderMinutes = 15
		};
	}

	/// <summary>Keeps the campaign's calendar event in step after a save; runs in the background and reports by toast.</summary>
	private async void GoogleSyncCampaignEvent(string campaignId)
	{
		BroadcastCampaign campaign = BroadcastFindCampaign(BroadcastGetStore(), campaignId);
		if (campaign == null || !Google.Connected)
		{
			return;
		}
		try
		{
			if (!campaign.Calendar)
			{
				if (!string.IsNullOrEmpty(campaign.CalendarEventId))
				{
					string old = campaign.CalendarEventId;
					await GoogleApi.DeleteEventAsync(old);
					campaign.CalendarEventId = "";
					BroadcastPersist();
				}
				return;
			}
			GoogleEventInput input = GoogleCampaignEvent(campaign);
			if (input == null)
			{
				return;
			}
			// 1.0.18: the user ticked "Add to Google Calendar"; ask Google for Calendar now if it was never allowed.
			await GoogleEnsureScopeAsync(GoogleConfig.ScopeCalendar);
			var saved = await GoogleApi.UpsertEventAsync(input, campaign.CalendarEventId);
			campaign.CalendarEventId = saved.Id;
			BroadcastPersist();
			GoogleToast(GoogleText("Campaign added to Google Calendar.", "أُضيفت الحملة إلى تقويم Google."), "success");
		}
		catch (GoogleException ex)
		{
			Utils.LogError("Google calendar", new Exception(ex.Kind + " " + ex.Detail));
			if (ex.Kind == GoogleErrorKind.Reconnect || ex.Kind == GoogleErrorKind.MissingPermission)
			{
				PushGoogleStatus();
			}
			GoogleToast(GoogleText("The campaign is saved, but Google Calendar wasn't updated. ", "حُفظت الحملة، لكن تعذّر تحديث تقويم Google. ") + ex.Message, "error");
		}
		catch (Exception ex)
		{
			Utils.LogError("Google calendar", ex);
			GoogleToast(GoogleText("The campaign is saved, but Google Calendar wasn't updated. ", "حُفظت الحملة، لكن تعذّر تحديث تقويم Google. ") + ex.Message, "error");
		}
	}

	private async void GoogleDeleteCampaignEvent(string eventId)
	{
		if (string.IsNullOrEmpty(eventId) || !Google.Connected)
		{
			return;
		}
		try
		{
			await GoogleApi.DeleteEventAsync(eventId);
		}
		catch (Exception ex)
		{
			Utils.LogError("Google calendar", ex);
		}
	}

	private void GoogleToast(string message, string kind)
	{
		if (webShell == null || !webShell.IsReady || IsDisposed)
		{
			return;
		}
		webShell.PostObject(new { type = "toast", message, kind });
	}

	// ----- Sheets ----------------------------------------------------------------------------

	private WebCommandResult GoogleExportSheet(JObject payload)
	{
		string source = (payload.Value<string>("source") ?? "contacts").ToLowerInvariant();
		bool rtl = GoogleArabic();
		string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
		string title;
		string tab;
		List<string> header;
		List<IList<string>> rows;
		if (source == "leads")
		{
			List<MapsPlaceRow> leads = GoogleLeadRows(payload);
			title = MapsExportName(payload.Value<string>("q") ?? "", payload.Value<string>("jobId") ?? "");
			tab = GoogleText("Leads", "النتائج");
			header = (rtl ? MapsExportHeadersArabic : MapsExportHeaders).ToList();
			rows = leads.Select(row => (IList<string>)MapsExportCells(row).ToList()).ToList();
		}
		else if (source == "campaigns")
		{
			BroadcastStore store = BroadcastGetStore();
			string id = (payload.Value<string>("id") ?? "").Trim();
			List<BroadcastCampaign> campaigns = store.Campaigns.Where(item => item != null && (id.Length == 0 || string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))).ToList();
			title = (campaigns.Count == 1 ? GoogleText("Campaign report: ", "تقرير حملة: ") + campaigns[0].Name : GoogleText("Yajes Plus campaign report", "تقرير حملات ياجس بلس")) + " " + stamp;
			tab = GoogleText("Report", "التقرير");
			header = new List<string>
			{
				GoogleText("Campaign", "الحملة"), GoogleText("Kind", "النوع"), GoogleText("Status", "الحالة"), GoogleText("Enabled", "مفعّلة"),
				GoogleText("Sent", "أُرسل"), GoogleText("Failed", "فشل"), GoogleText("Skipped", "تم تجاوزه"), GoogleText("Targets", "الأهداف"),
				GoogleText("Last run", "آخر تشغيل"), GoogleText("Next run", "التشغيل القادم"), GoogleText("Message", "الرسالة")
			};
			rows = campaigns.Select(campaign => (IList<string>)new List<string>
			{
				campaign.Name, BroadcastKindLabel(campaign.Kind), BroadcastStatusLabel(campaign.Status), campaign.Enabled ? GoogleText("Yes", "نعم") : GoogleText("No", "لا"),
				campaign.Sent.ToString(CultureInfo.InvariantCulture), campaign.Failed.ToString(CultureInfo.InvariantCulture), campaign.Skipped.ToString(CultureInfo.InvariantCulture),
				campaign.Targets.Count.ToString(CultureInfo.InvariantCulture), campaign.LastRun ?? "", campaign.NextRun ?? "", campaign.Message ?? ""
			}).ToList();
		}
		else if (source == "delivery")
		{
			// rpt: delivery reports - per-recipient report of one campaign run; "id" is the report run id.
			ReportsSheetData(payload, stamp, out title, out tab, out header, out rows);
		}
		else
		{
			title = GoogleText("Yajes Plus contacts ", "جهات اتصال ياجس بلس ") + stamp;
			tab = GoogleText("Contacts", "جهات الاتصال");
			header = new List<string> { GoogleText("Name", "الاسم"), GoogleText("Phone", "الجوال") };
			rows = GoogleGridContacts().Select(row => (IList<string>)new List<string> { row.Name, row.Phone }).ToList();
		}
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(GoogleText("There is nothing to export yet.", "ما فيه بيانات للتصدير حاليًا."));
		}
		return new WebCommandResult
		{
			Async = () => GoogleRun(async () =>
			{
				GoogleSheetResult sheet = await GoogleApi.CreateSheetAsync(title, tab, header, rows, rtl);
				GoogleOpenUrl(sheet.Url);
				return new { url = sheet.Url, rows = sheet.Rows };
			}, GoogleConfig.ScopeSheets)
		};
	}
}
