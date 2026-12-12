using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HelloWhats.Contacts;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace HelloWhats;

public partial class WaSenderForm
{
	private sealed class GoogleSyncRow
	{
		public string Number { get; set; } = "";

		public string Name { get; set; } = "";

		public string Organization { get; set; } = "";

		public string Email { get; set; } = "";

		public string Notes { get; set; } = "";
	}

	private sealed class GoogleSyncParseResult
	{
		public List<GoogleSyncRow> Rows { get; } = new List<GoogleSyncRow>();

		public int Skipped { get; set; }

		public int Duplicates { get; set; }

		public bool Truncated { get; set; }

		public int Total { get; set; }

		public string CacheError { get; set; } = "";
	}

	private const int GoogleSyncMaxRows = 100000;

	private const int GoogleSyncPreviewRows = 50;

	private static readonly bool googleSyncRegistered = RegisterToolCommands("google-sync.", (form, type, payload) => form.ExecuteGoogleSyncCommand(type, payload));

	private static readonly string[] GoogleSyncGoogleHeader =
	{
		"Name", "Given Name", "Family Name", "Additional Name", "Name Prefix", "Name Suffix", "Nickname", "File As",
		"Organization Name", "Organization Title", "Organization Department", "Birthday", "Notes", "Photo", "Labels",
		"E-mail 1 - Type", "E-mail 1 - Value", "Phone 1 - Type", "Phone 1 - Value", "Phone 2 - Type", "Phone 2 - Value",
		"Address 1 - Type", "Address 1 - Formatted", "Address 1 - Street", "Address 1 - City", "Address 1 - Region",
		"Address 1 - Postal Code", "Address 1 - Country", "Website 1 - Type", "Website 1 - Value", "Group Membership"
	};

	private readonly List<GoogleSyncRow> googleSyncRows = new List<GoogleSyncRow>();

	private bool googleSyncLoaded;

	private bool googleSyncBusy;

	private string googleSyncSource = "";

	private string googleSyncUpdatedAt = "";

	private string googleSyncCacheError = "";

	private static string GoogleSyncText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private void GoogleSyncEnsureIdle()
	{
		if (googleSyncBusy)
		{
			throw new InvalidOperationException(GoogleSyncText("Wait for the current pull to finish.", "انتظر انتهاء السحب الحالي."));
		}
	}

	private WebCommandResult ExecuteGoogleSyncCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "google-sync.state":
			return new WebCommandResult { Data = GoogleSyncSnapshot() };
		case "google-sync.pull":
			return GoogleSyncPull();
		case "google-sync.import":
			return GoogleSyncImport(payload);
		case "google-sync.paste":
			return GoogleSyncPaste(payload);
		case "google-sync.export-google":
			return GoogleSyncExportGoogle(payload);
		case "google-sync.vcard":
			return GoogleSyncExportVCard(payload);
		case "google-sync.push":
			return GoogleSyncPush();
		case "google-sync.clear":
			return GoogleSyncClear();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult GoogleSyncPull()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				if (googleSyncBusy)
				{
					throw new InvalidOperationException(GoogleSyncText("A pull is already running.", "توجد عملية سحب قيد التشغيل بالفعل."));
				}
				googleSyncBusy = true;
				try
				{
					WaSenderBrowser browser = Utils.waSenderBrowser;
					if (browser == null || browser.IsDisposed)
					{
						throw new InvalidOperationException(GoogleSyncText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
					}
					WebView2 view = Utils.GetActiveWebView(browser);
					if (view == null || view.IsDisposed || view.CoreWebView2 == null)
					{
						throw new InvalidOperationException(GoogleSyncText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
					}
					bool injected = await GoogleSyncTimeout(WPPHelper.isWPPinjected(view), 30, GoogleSyncText("Checking WhatsApp took too long.", "استغرق التحقق من واتساب وقتًا طويلًا."));
					if (!injected)
					{
						await GoogleSyncTimeoutTask(ProjectCommon.injectWapi(view, Config.GetSysFolderPath()), 120, GoogleSyncText("Injecting the WhatsApp helper timed out.", "انتهت مهلة حقن مساعد واتساب."));
						await Task.Delay(800);
					}
					try
					{
						await GoogleSyncTimeout(WPPHelper.isListReady(view), 60, GoogleSyncText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."));
					}
					catch (TimeoutException)
					{
					}
					List<WAPI_ContactModel> contacts = null;
					for (int attempt = 0; attempt < 4; attempt++)
					{
						contacts = await GoogleSyncTimeout(WPPHelper.getMyContacts(view), 120, GoogleSyncText("Loading contacts timed out.", "انتهت مهلة تحميل جهات الاتصال."));
						if (contacts != null && contacts.Count > 0)
						{
							break;
						}
						await Task.Delay(2500);
					}
					if (contacts == null || contacts.Count == 0)
					{
						GoogleSyncEnsureLoaded();
						if (googleSyncRows.Count > 0)
						{
							return new
							{
								count = googleSyncRows.Count,
								duplicates = 0,
								skipped = 0,
								truncated = false,
								cacheError = googleSyncCacheError,
								cached = true,
								warning = GoogleSyncText("WhatsApp did not return contacts this time. Showing the saved Google Contacts cache.", "لم يُرجع واتساب جهات الاتصال هذه المرة. يتم عرض ذاكرة Google Contacts المحفوظة."),
								snapshot = GoogleSyncSnapshot()
							};
						}
						throw new InvalidOperationException(GoogleSyncText("WhatsApp returned no contacts. Open a chat, wait for it to finish loading, then try again.", "لم يُرجع واتساب أي جهات. افتح محادثة وانتظر اكتمال التحميل ثم أعد المحاولة."));
					}
					List<GoogleSyncRow> pulled = new List<GoogleSyncRow>();
					HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					int duplicates = 0;
					int skipped = 0;
					bool truncated = false;
					foreach (WAPI_ContactModel contact in contacts)
					{
						if (contact == null)
						{
							continue;
						}
						if (contact.isGroup)
						{
							skipped++;
							continue;
						}
						string number = GoogleSyncNormalizeNumber(contact.number);
						if (number.Length == 0)
						{
							skipped++;
							continue;
						}
						string key = GoogleSyncKey(number);
						if (key.Length == 0 || !seen.Add(key))
						{
							duplicates++;
							continue;
						}
						if (pulled.Count >= GoogleSyncMaxRows)
						{
							truncated = true;
							break;
						}
						string name = GoogleSyncCleanName(contact.Name);
						if (name.Length == 0)
						{
							name = GoogleSyncCleanName(contact.fullName);
						}
						pulled.Add(new GoogleSyncRow { Number = number, Name = name });
					}
					if (pulled.Count == 0)
					{
						throw new InvalidOperationException(GoogleSyncText("No valid phone numbers were found in WhatsApp contacts.", "لم يتم العثور على أرقام هاتف صالحة في جهات واتساب."));
					}
					googleSyncLoaded = true;
					googleSyncRows.Clear();
					googleSyncRows.AddRange(pulled);
					googleSyncSource = "whatsapp";
					googleSyncUpdatedAt = GoogleSyncNow();
					googleSyncCacheError = GoogleSyncSaveCache();
					return new
					{
						count = googleSyncRows.Count,
						duplicates,
						skipped,
						truncated,
						cacheError = googleSyncCacheError,
						preview = GoogleSyncPreview(googleSyncRows, GoogleSyncPreviewRows),
						snapshot = GoogleSyncSnapshot()
					};
				}
				finally
				{
					googleSyncBusy = false;
				}
			}
		};
	}

	private WebCommandResult GoogleSyncImport(JObject payload)
	{
		GoogleSyncEnsureIdle();
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
			{
				Title = GoogleSyncText("Choose a Google Contacts CSV", "اختر ملف CSV لجهات Google"),
				Filter = GoogleSyncText("CSV file (*.csv)|*.csv|All files (*.*)|*.*", "ملف CSV (*.csv)|*.csv|كل الملفات (*.*)|*.*"),
				DefaultExt = "csv",
				CheckFileExists = true,
				Multiselect = false,
				RestoreDirectory = true
			});
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true } };
			}
			path = dialog.FileName;
		}
		if (!File.Exists(path))
		{
			throw new FileNotFoundException(GoogleSyncText("The CSV file was not found.", "لم يتم العثور على ملف CSV."), path);
		}
		GoogleSyncParseResult result = GoogleSyncParseCsv(File.ReadAllText(path, Encoding.UTF8), "csv");
		if (result.Rows.Count == 0 && result.Duplicates == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("No usable phone numbers were found in that CSV.", "لم يتم العثور على أرقام هاتف صالحة في ملف CSV."));
		}
		return new WebCommandResult { Data = GoogleSyncImportPayload(result) };
	}

	private WebCommandResult GoogleSyncPaste(JObject payload)
	{
		GoogleSyncEnsureIdle();
		string text = payload.Value<string>("text") ?? "";
		if (string.IsNullOrWhiteSpace(text))
		{
			throw new InvalidOperationException(GoogleSyncText("Paste Google Contacts CSV text first.", "الصق نص CSV لجهات Google أولًا."));
		}
		GoogleSyncParseResult result = GoogleSyncParseCsv(text, "paste");
		if (result.Rows.Count == 0 && result.Duplicates == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("No usable phone numbers were found in the pasted CSV.", "لم يتم العثور على أرقام هاتف صالحة في CSV الملصق."));
		}
		return new WebCommandResult { Data = GoogleSyncImportPayload(result) };
	}

	private object GoogleSyncImportPayload(GoogleSyncParseResult result)
	{
		return new
		{
			added = result.Rows.Count,
			skipped = result.Skipped,
			duplicates = result.Duplicates,
			total = googleSyncRows.Count,
			truncated = result.Truncated,
			cacheError = result.CacheError,
			preview = GoogleSyncPreview(result.Rows, GoogleSyncPreviewRows),
			rows = GoogleSyncPreview(result.Rows, GoogleSyncMaxRows),
			snapshot = GoogleSyncSnapshot()
		};
	}

	private WebCommandResult GoogleSyncExportGoogle(JObject payload)
	{
		GoogleSyncEnsureIdle();
		GoogleSyncEnsureLoaded();
		if (googleSyncRows.Count == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("Pull or import contacts before exporting.", "اسحب أو استورد جهات الاتصال قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = GoogleSyncText("Export Google Contacts CSV", "تصدير ملف جهات Google"),
				Filter = GoogleSyncText("CSV file (*.csv)|*.csv", "ملف CSV (*.csv)|*.csv"),
				FileName = GoogleSyncText("Yajes Google Contacts ", "جهات Google ياجز ") + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".csv",
				DefaultExt = "csv",
				AddExtension = true,
				OverwritePrompt = true
			});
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
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(string.Join(",", GoogleSyncGoogleHeader.Select(GoogleSyncCsvEscape)));
		int exported = 0;
		int skipped = 0;
		foreach (GoogleSyncRow row in googleSyncRows)
		{
			if (row == null || string.IsNullOrWhiteSpace(row.Number))
			{
				skipped++;
				continue;
			}
			string name = string.IsNullOrWhiteSpace(row.Name) ? row.Number : row.Name;
			string[] fields = new string[31];
			fields[0] = name;
			fields[1] = name;
			fields[7] = name;
			fields[8] = row.Organization;
			fields[12] = row.Notes;
			fields[15] = string.IsNullOrWhiteSpace(row.Email) ? "" : "Home";
			fields[16] = row.Email;
			fields[17] = "Mobile";
			fields[18] = row.Number;
			fields[30] = "* myContacts";
			builder.AppendLine(string.Join(",", fields.Select(GoogleSyncCsvEscape)));
			exported++;
		}
		if (exported == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("There are no valid numbers to export.", "لا توجد أرقام صالحة للتصدير."));
		}
		File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		return new WebCommandResult { Data = new { cancelled = false, path, exported, skipped } };
	}

	private WebCommandResult GoogleSyncExportVCard(JObject payload)
	{
		GoogleSyncEnsureIdle();
		GoogleSyncEnsureLoaded();
		if (googleSyncRows.Count == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("Pull or import contacts before exporting.", "اسحب أو استورد جهات الاتصال قبل التصدير."));
		}
		List<GoogleSyncRow> rows = GoogleSyncSelectedRows(payload);
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("Choose at least one row to export.", "اختر صفًا واحدًا على الأقل للتصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = GoogleSyncText("Export vCard contacts", "تصدير جهات vCard"),
				Filter = GoogleSyncText("vCard file (*.vcf)|*.vcf", "ملف vCard (*.vcf)|*.vcf"),
				FileName = GoogleSyncText("Yajes Google Contacts ", "جهات Google ياجز ") + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".vcf",
				DefaultExt = "vcf",
				AddExtension = true,
				OverwritePrompt = true
			});
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "" } };
			}
			path = dialog.FileName;
		}
		if (!path.EndsWith(".vcf", StringComparison.OrdinalIgnoreCase))
		{
			path += ".vcf";
		}
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		StringBuilder builder = new StringBuilder();
		int exported = 0;
		int skipped = 0;
		foreach (GoogleSyncRow row in rows)
		{
			if (row == null || string.IsNullOrWhiteSpace(row.Number))
			{
				skipped++;
				continue;
			}
			string name = string.IsNullOrWhiteSpace(row.Name) ? row.Number : row.Name;
			builder.AppendLine("BEGIN:VCARD");
			builder.AppendLine("VERSION:3.0");
			builder.AppendLine("FN:" + GoogleSyncVCardEscape(name));
			builder.AppendLine("N:;" + GoogleSyncVCardEscape(name) + ";;;");
			if (!string.IsNullOrWhiteSpace(row.Organization))
			{
				builder.AppendLine("ORG:" + GoogleSyncVCardEscape(row.Organization));
			}
			builder.AppendLine("TEL;TYPE=CELL:" + GoogleSyncVCardEscape(row.Number));
			if (!string.IsNullOrWhiteSpace(row.Email))
			{
				builder.AppendLine("EMAIL;TYPE=INTERNET:" + GoogleSyncVCardEscape(row.Email));
			}
			if (!string.IsNullOrWhiteSpace(row.Notes))
			{
				builder.AppendLine("NOTE:" + GoogleSyncVCardEscape(row.Notes));
			}
			builder.AppendLine("END:VCARD");
			exported++;
		}
		if (exported == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("There are no valid numbers to export.", "لا توجد أرقام صالحة للتصدير."));
		}
		File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return new WebCommandResult { Data = new { cancelled = false, path, exported, skipped } };
	}

	private WebCommandResult GoogleSyncPush()
	{
		GoogleSyncEnsureIdle();
		GoogleSyncEnsureLoaded();
		if (googleSyncRows.Count == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("Pull or import contacts before sending them to the grid.", "اسحب أو استورد جهات الاتصال قبل إرسالها إلى الجدول."));
		}
		HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string raw = Convert.ToString(row.Cells[0].Value) ?? "";
			string key = GoogleSyncKey(raw);
			if (key.Length > 0)
			{
				existing.Add(key);
			}
			string normalizedKey = GoogleSyncKey(GoogleSyncNormalizeNumber(raw));
			if (normalizedKey.Length > 0)
			{
				existing.Add(normalizedKey);
			}
		}
		int room = Math.Max(0, GoogleSyncMaxRows - ContactRowCount());
		if (room == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("The contact grid is full (100,000 rows).", "جدول جهات الاتصال ممتلئ (100,000 صف)."));
		}
		int added = 0;
		int duplicates = 0;
		int skipped = 0;
		List<GoogleSyncRow> toAdd = new List<GoogleSyncRow>();
		foreach (GoogleSyncRow row in googleSyncRows)
		{
			if (row == null)
			{
				continue;
			}
			string number = GoogleSyncNormalizeNumber(row.Number);
			if (number.Length == 0)
			{
				skipped++;
				continue;
			}
			string key = GoogleSyncKey(number);
			if (key.Length == 0 || !existing.Add(key))
			{
				duplicates++;
				continue;
			}
			if (toAdd.Count >= room)
			{
				skipped++;
				continue;
			}
			toAdd.Add(new GoogleSyncRow { Number = number, Name = GoogleSyncCleanName(row.Name) });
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
					gridRow.Cells[0].Value = toAdd[index].Number;
					if (gridTargets.Columns.Count > 1)
					{
						gridRow.Cells[1].Value = toAdd[index].Name;
					}
				}
				added = toAdd.Count;
			}
			finally
			{
				gridTargets.ResumeLayout();
			}
		}
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult
		{
			Data = new
			{
				added,
				duplicates,
				skipped,
				count = ContactRowCount()
			}
		};
	}

	private WebCommandResult GoogleSyncClear()
	{
		GoogleSyncEnsureIdle();
		googleSyncRows.Clear();
		googleSyncLoaded = true;
		googleSyncSource = "";
		googleSyncUpdatedAt = "";
		googleSyncCacheError = "";
		try
		{
			string path = GoogleSyncCachePath();
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex)
		{
			googleSyncCacheError = ex.Message;
			Utils.LogError("GoogleSync.Cache", ex);
		}
		return new WebCommandResult { Data = new { cleared = true, snapshot = GoogleSyncSnapshot() } };
	}

	private object GoogleSyncSnapshot()
	{
		return GoogleSyncSnapshotFields();
	}

	private object GoogleSyncSnapshotFields()
	{
		GoogleSyncEnsureLoaded();
		string path = GoogleSyncCachePath();
		return new
		{
			count = googleSyncRows.Count,
			source = googleSyncSource,
			updatedAt = googleSyncUpdatedAt,
			cachePath = path,
			cacheFile = Path.GetFileName(path),
			cacheExists = File.Exists(path),
			cacheError = googleSyncCacheError,
			max = GoogleSyncMaxRows,
			preview = GoogleSyncPreview(googleSyncRows, 200)
		};
	}

	private string GoogleSyncCachePath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "google-sync.json");
	}

	private void GoogleSyncEnsureLoaded()
	{
		if (googleSyncLoaded)
		{
			return;
		}
		googleSyncLoaded = true;
		string path = GoogleSyncCachePath();
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			JObject root = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
			string source = (root.Value<string>("source") ?? "").Trim();
			googleSyncSource = source.Length > 0 ? source : "cache";
			string updated = (root.Value<string>("updatedAt") ?? "").Trim();
			googleSyncUpdatedAt = updated.Length > 0 ? updated : File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			JArray rows = root["rows"] as JArray;
			if (rows == null)
			{
				return;
			}
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (JToken token in rows)
			{
				if (googleSyncRows.Count >= GoogleSyncMaxRows)
				{
					break;
				}
				if (token.Type != JTokenType.Object)
				{
					continue;
				}
				string number = GoogleSyncNormalizeNumber(token.Value<string>("number"));
				if (number.Length == 0)
				{
					continue;
				}
				string key = GoogleSyncKey(number);
				if (key.Length == 0 || !seen.Add(key))
				{
					continue;
				}
				googleSyncRows.Add(new GoogleSyncRow
				{
					Number = number,
					Name = GoogleSyncCleanName(token.Value<string>("name")),
					Organization = GoogleSyncCleanText(token.Value<string>("organization"), 200),
					Email = GoogleSyncCleanText(token.Value<string>("email"), 320),
					Notes = GoogleSyncCleanText(token.Value<string>("notes"), 2000)
				});
			}
		}
		catch (Exception ex)
		{
			googleSyncCacheError = ex.Message;
			Utils.LogError("GoogleSync.Cache", ex);
		}
	}

	private string GoogleSyncSaveCache()
	{
		try
		{
			string path = GoogleSyncCachePath();
			string directory = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}
			JArray rows = new JArray();
			foreach (GoogleSyncRow row in googleSyncRows)
			{
				rows.Add(new JObject
				{
					["number"] = row.Number,
					["name"] = row.Name,
					["organization"] = row.Organization,
					["email"] = row.Email,
					["notes"] = row.Notes
				});
			}
			JObject root = new JObject
			{
				["source"] = googleSyncSource,
				["updatedAt"] = googleSyncUpdatedAt,
				["rows"] = rows
			};
			File.WriteAllText(path, root.ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			return "";
		}
		catch (Exception ex)
		{
			Utils.LogError("GoogleSync.Cache", ex);
			return ex.Message;
		}
	}

	private GoogleSyncParseResult GoogleSyncParseCsv(string text, string source)
	{
		GoogleSyncEnsureLoaded();
		if (googleSyncRows.Count >= GoogleSyncMaxRows)
		{
			throw new InvalidOperationException(GoogleSyncText("The staged list is full (100,000 rows). Clear it before importing.", "قائمة الصفوف ممتلئة (100,000 صف). امسحها قبل الاستيراد."));
		}
		List<List<string>> records = GoogleSyncCsvRecords(text);
		if (records.Count == 0)
		{
			throw new InvalidOperationException(GoogleSyncText("The CSV is empty.", "ملف CSV فارغ."));
		}
		GoogleSyncParseResult result = new GoogleSyncParseResult();
		Dictionary<string, int> headers = null;
		int firstRow = 0;
		if (GoogleSyncLooksLikeHeader(records[0]))
		{
			headers = GoogleSyncHeaderMap(records[0]);
			firstRow = 1;
		}
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (GoogleSyncRow existing in googleSyncRows)
		{
			string key = GoogleSyncKey(existing.Number);
			if (key.Length > 0)
			{
				seen.Add(key);
			}
		}
		int room = GoogleSyncMaxRows - googleSyncRows.Count;
		for (int index = firstRow; index < records.Count; index++)
		{
			List<string> record = records[index];
			if (GoogleSyncRecordEmpty(record))
			{
				continue;
			}
			string name = GoogleSyncRecordName(record, headers);
			string organization = GoogleSyncCleanText(GoogleSyncRecordValue(record, headers, "organization"), 200);
			string email = GoogleSyncCleanText(GoogleSyncFirstValue(GoogleSyncRecordValue(record, headers, "email")), 320);
			string notes = GoogleSyncCleanText(GoogleSyncRecordValue(record, headers, "notes").Replace("\r\n", "\n").Replace('\r', '\n'), 2000);
			List<string> phones = new List<string>();
			phones.AddRange(GoogleSyncPhoneValues(GoogleSyncRecordValue(record, headers, "phone1")));
			phones.AddRange(GoogleSyncPhoneValues(GoogleSyncRecordValue(record, headers, "phone2")));
			if (phones.Count == 0)
			{
				result.Skipped++;
				continue;
			}
			foreach (string phone in phones)
			{
				string number = GoogleSyncNormalizeNumber(phone);
				if (number.Length == 0)
				{
					result.Skipped++;
					continue;
				}
				string key = GoogleSyncKey(number);
				if (key.Length == 0 || !seen.Add(key))
				{
					result.Duplicates++;
					continue;
				}
				if (result.Rows.Count >= room)
				{
					result.Truncated = true;
					break;
				}
				result.Rows.Add(new GoogleSyncRow
				{
					Number = number,
					Name = name,
					Organization = organization,
					Email = email,
					Notes = notes
				});
			}
			if (result.Truncated)
			{
				break;
			}
		}
		if (result.Rows.Count > 0)
		{
			googleSyncRows.AddRange(result.Rows);
			googleSyncSource = source;
			googleSyncUpdatedAt = GoogleSyncNow();
			result.CacheError = GoogleSyncSaveCache();
			googleSyncCacheError = result.CacheError;
		}
		result.Total = googleSyncRows.Count;
		return result;
	}

	private static List<List<string>> GoogleSyncCsvRecords(string text)
	{
		List<List<string>> records = new List<List<string>>();
		string input = (text ?? "").TrimStart('\uFEFF');
		List<string> record = new List<string>();
		StringBuilder field = new StringBuilder();
		bool quoted = false;
		for (int index = 0; index < input.Length; index++)
		{
			char character = input[index];
			if (quoted)
			{
				if (character == '"')
				{
					if (index + 1 < input.Length && input[index + 1] == '"')
					{
						field.Append('"');
						index++;
					}
					else
					{
						quoted = false;
					}
				}
				else
				{
					field.Append(character);
				}
				continue;
			}
			if (character == '"')
			{
				quoted = true;
			}
			else if (character == ',')
			{
				record.Add(field.ToString());
				field.Clear();
			}
			else if (character == '\r' || character == '\n')
			{
				if (character == '\r' && index + 1 < input.Length && input[index + 1] == '\n')
				{
					index++;
				}
				record.Add(field.ToString());
				field.Clear();
				records.Add(record);
				record = new List<string>();
			}
			else
			{
				field.Append(character);
			}
		}
		if (field.Length > 0 || record.Count > 0)
		{
			record.Add(field.ToString());
			records.Add(record);
		}
		return records;
	}

	private static bool GoogleSyncLooksLikeHeader(List<string> record)
	{
		int matches = 0;
		foreach (string cell in record)
		{
			if (GoogleSyncKnownHeader(GoogleSyncHeaderKey(cell)))
			{
				matches++;
			}
		}
		return matches >= 2 || (matches == 1 && record.Count == 1);
	}

	private static bool GoogleSyncKnownHeader(string key)
	{
		if (key.Length == 0)
		{
			return false;
		}
		if (key == "name" || key == "given name" || key == "family name" || key == "organization name" || key == "notes" || key == "e-mail 1 - value" || key == "email 1 - value" || key == "phone 1 - value" || key == "phone 2 - value" || key == "number" || key == "phone" || key == "mobile")
		{
			return true;
		}
		return key.StartsWith("phone ", StringComparison.Ordinal) || key.StartsWith("e-mail ", StringComparison.Ordinal) || key.StartsWith("email ", StringComparison.Ordinal);
	}

	private static Dictionary<string, int> GoogleSyncHeaderMap(List<string> record)
	{
		Dictionary<string, int> headers = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int index = 0; index < record.Count; index++)
		{
			string key = GoogleSyncHeaderKey(record[index]);
			if (key.Length > 0 && !headers.ContainsKey(key))
			{
				headers[key] = index;
			}
		}
		return headers;
	}

	private static string GoogleSyncHeaderKey(string value)
	{
		string text = (value ?? "").Replace("\uFEFF", "").Replace('\u00A0', ' ').Replace('\t', ' ').Trim().ToLowerInvariant();
		text = text.Replace('\u2010', '-').Replace('\u2011', '-').Replace('\u2012', '-').Replace('\u2013', '-').Replace('\u2014', '-');
		while (text.Contains("  "))
		{
			text = text.Replace("  ", " ");
		}
		return text;
	}

	private static string GoogleSyncRecordValue(List<string> record, Dictionary<string, int> headers, string field)
	{
		int column;
		if (headers == null)
		{
			if (field == "phone1")
			{
				column = 0;
			}
			else if (field == "name")
			{
				column = 1;
			}
			else
			{
				column = -1;
			}
		}
		else
		{
			column = GoogleSyncFieldColumn(headers, field);
		}
		if (column < 0 || column >= record.Count)
		{
			return "";
		}
		return (record[column] ?? "").Trim();
	}

	private static int GoogleSyncFieldColumn(Dictionary<string, int> headers, string field)
	{
		switch (field)
		{
		case "name":
			return GoogleSyncColumn(headers, "name", "full name", "display name", "contact name", "الاسم", "الاسم الكامل");
		case "given":
			return GoogleSyncColumn(headers, "given name", "first name", "الاسم الأول");
		case "family":
			return GoogleSyncColumn(headers, "family name", "last name", "surname", "اسم العائلة");
		case "organization":
			return GoogleSyncColumn(headers, "organization name", "organization", "company", "company name", "org", "المؤسسة", "اسم المؤسسة", "الشركة");
		case "phone1":
			return GoogleSyncColumn(headers, "phone 1 - value", "phone 1", "phone", "phone number", "mobile", "mobile phone", "number", "whatsapp", "whatsapp number", "الهاتف", "الجوال", "رقم", "رقم الهاتف", "رقم الجوال");
		case "phone2":
			return GoogleSyncColumn(headers, "phone 2 - value", "phone 2", "mobile 2", "home phone", "work phone", "الهاتف 2", "الجوال 2");
		case "email":
			return GoogleSyncColumn(headers, "e-mail 1 - value", "email 1 - value", "e-mail", "email", "e-mail address", "email address", "البريد", "البريد الإلكتروني");
		case "notes":
			return GoogleSyncColumn(headers, "notes", "note", "ملاحظات", "ملاحظة");
		default:
			return -1;
		}
	}

	private static int GoogleSyncColumn(Dictionary<string, int> headers, params string[] names)
	{
		foreach (string name in names)
		{
			if (headers.TryGetValue(name, out int index))
			{
				return index;
			}
		}
		return -1;
	}

	private static string GoogleSyncRecordName(List<string> record, Dictionary<string, int> headers)
	{
		string name = GoogleSyncCleanName(GoogleSyncRecordValue(record, headers, "name"));
		if (name.Length > 0)
		{
			return name;
		}
		string given = GoogleSyncCleanName(GoogleSyncRecordValue(record, headers, "given"));
		string family = GoogleSyncCleanName(GoogleSyncRecordValue(record, headers, "family"));
		string combined = (given + " " + family).Trim();
		if (combined.Length > 0)
		{
			return GoogleSyncCleanName(combined);
		}
		return GoogleSyncCleanName(GoogleSyncRecordValue(record, headers, "organization"));
	}

	private static bool GoogleSyncRecordEmpty(List<string> record)
	{
		foreach (string cell in record)
		{
			if (!string.IsNullOrWhiteSpace(cell))
			{
				return false;
			}
		}
		return true;
	}

	private static IEnumerable<string> GoogleSyncPhoneValues(string value)
	{
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			yield break;
		}
		foreach (string part in text.Split(new[] { ":::" }, StringSplitOptions.None))
		{
			string normalized = part.Replace("\r\n", "\n").Replace('\r', '\n');
			foreach (string line in normalized.Split('\n'))
			{
				string item = line.Trim();
				if (item.Length > 0)
				{
					yield return item;
				}
			}
		}
	}

	private static string GoogleSyncFirstValue(string value)
	{
		foreach (string item in GoogleSyncPhoneValues(value))
		{
			return item;
		}
		return "";
	}

	private static string GoogleSyncKey(string value)
	{
		return ContactTextParser.NormalizeKey(GoogleSyncAsciiDigits(GoogleSyncStripDirectionMarks(value)));
	}

	private static string GoogleSyncNormalizeNumber(string value)
	{
		string text = GoogleSyncAsciiDigits(GoogleSyncStripDirectionMarks(value));
		if (text.Length == 0)
		{
			return "";
		}
		int at = text.IndexOf('@');
		if (at >= 0)
		{
			text = text.Substring(0, at);
		}
		text = text.Trim();
		if (text.Length == 0)
		{
			return "";
		}
		string normalized = ContactTextParser.NormalizeNumber(text);
		if (normalized.Length > 0)
		{
			return normalized;
		}
		string digits = new string(text.Where(char.IsDigit).ToArray());
		if (digits.Length < 6 || digits.Length > 20)
		{
			return "";
		}
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		return text.StartsWith("+", StringComparison.Ordinal) ? "+" + digits : digits;
	}

	private static string GoogleSyncAsciiDigits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char character in value)
		{
			if (character >= '\u0660' && character <= '\u0669')
			{
				builder.Append((char)('0' + (character - '\u0660')));
			}
			else if (character >= '\u06F0' && character <= '\u06F9')
			{
				builder.Append((char)('0' + (character - '\u06F0')));
			}
			else
			{
				builder.Append(character);
			}
		}
		return builder.ToString();
	}

	private static string GoogleSyncStripDirectionMarks(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder clean = new StringBuilder(value.Length);
		foreach (char character in value)
		{
			if (character == '\uFEFF' || character == '\u200E' || character == '\u200F' || character == '\u061C' || (character >= '\u202A' && character <= '\u202E') || (character >= '\u2066' && character <= '\u2069'))
			{
				continue;
			}
			clean.Append(character);
		}
		return clean.ToString().Trim();
	}

	private static string GoogleSyncCleanName(string value)
	{
		string text = GoogleSyncStripDirectionMarks(value);
		if (text.Length == 0)
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(text.Length);
		bool space = false;
		foreach (char character in text)
		{
			if (char.IsWhiteSpace(character))
			{
				space = builder.Length > 0;
				continue;
			}
			if (space)
			{
				builder.Append(' ');
				space = false;
			}
			builder.Append(character);
		}
		string name = builder.ToString();
		return name.Length > 120 ? name.Substring(0, 120) : name;
	}

	private static string GoogleSyncCleanText(string value, int maxLength)
	{
		string text = GoogleSyncStripDirectionMarks(value);
		if (maxLength > 0 && text.Length > maxLength)
		{
			text = text.Substring(0, maxLength);
		}
		return text;
	}

	private static List<object> GoogleSyncPreview(IEnumerable<GoogleSyncRow> rows, int limit)
	{
		return (rows ?? Enumerable.Empty<GoogleSyncRow>())
			.Where(row => row != null)
			.Take(limit)
			.Select(row => (object)new
			{
				number = row.Number,
				name = row.Name,
				organization = row.Organization,
				email = row.Email
			})
			.ToList();
	}

	private List<GoogleSyncRow> GoogleSyncSelectedRows(JObject payload)
	{
		JArray indexes = payload == null ? null : payload["indexes"] as JArray;
		if (indexes == null || indexes.Count == 0)
		{
			return new List<GoogleSyncRow>(googleSyncRows);
		}
		List<GoogleSyncRow> rows = new List<GoogleSyncRow>();
		HashSet<int> seen = new HashSet<int>();
		foreach (JToken token in indexes)
		{
			if (int.TryParse(Convert.ToString(token, CultureInfo.InvariantCulture), out int index) && index >= 0 && index < googleSyncRows.Count && seen.Add(index))
			{
				rows.Add(googleSyncRows[index]);
			}
		}
		return rows;
	}

	private static string GoogleSyncNow()
	{
		return DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
	}

	private static string GoogleSyncCsvEscape(string value)
	{
		string text = value ?? "";
		if (text.Contains(",") || text.Contains("\"") || text.Contains("\r") || text.Contains("\n"))
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}

	private static string GoogleSyncVCardEscape(string value)
	{
		return (value ?? "")
			.Replace("\\", "\\\\")
			.Replace("\r\n", "\\n")
			.Replace("\n", "\\n")
			.Replace("\r", "\\n")
			.Replace(";", "\\;")
			.Replace(",", "\\,");
	}

	private static async Task GoogleSyncTimeoutTask(Task task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
			throw new TimeoutException(message);
		}
		await task;
	}

	private static async Task<T> GoogleSyncTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
			throw new TimeoutException(message);
		}
		return await task;
	}
}
