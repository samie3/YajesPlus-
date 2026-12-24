using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Backup;
using YajesPlus.Contacts;

namespace YajesPlus;

// 1.0.28 (compliance), the app side of YajesPlus/Contacts/OptOut.cs and YajesPlus/Backup/BackupArchive.cs:
//   * opt-out: a WhatsApp reply that asks to stop (YajesForm.Inbox.cs) puts the sender on the opt-out list in
//     contacts.db (logged with time and source); Contacts and Settings > Sending mark people opted out / back in;
//     every send path (RunSingle, the review before Start, Broadcast studio) skips the opt-out list and the block list
//     through SendExclusionsCurrent();
//   * the stop line ("للإيقاف أرسل: إلغاء" / "To stop these messages, reply STOP") is added to campaign messages
//     (Settings > Sending, on by default; compliance.json);
//   * backup / restore of the user's data in one file (Settings > Advanced).
// Bridge commands: compliance.state, compliance.save, optout.list, optout.set, backup.create, backup.pick,
// backup.restore.
public partial class YajesForm
{
	private static readonly bool complianceCommandsRegistered = RegisterToolCommands("compliance.", (form, type, payload) => form.ExecuteComplianceCommand(type, payload));

	private static readonly bool optOutCommandsRegistered = RegisterToolCommands("optout.", (form, type, payload) => form.ExecuteComplianceCommand(type, payload));

	private static readonly bool backupCommandsRegistered = RegisterToolCommands("backup.", (form, type, payload) => form.ExecuteComplianceCommand(type, payload));

	private sealed class ComplianceSettings
	{
		/// <summary>Replies like STOP / إلغاء put the sender on the opt-out list.</summary>
		public bool DetectKeywords { get; set; } = true;

		/// <summary>Campaign messages get the stop line (default on).</summary>
		public bool AppendOptOutLine { get; set; } = true;

		/// <summary>The user's own stop line; empty = the Arabic or English default, by the message's language.</summary>
		public string OptOutLine { get; set; } = "";
	}

	private static readonly object complianceLock = new object();

	private static ComplianceSettings complianceSettings;

	private static ContactStore complianceStore;

	private static SendExclusions complianceExclusions;

	private static DateTime complianceExclusionsAt = DateTime.MinValue;

	private static int complianceVersion;

	private static int complianceExclusionsVersion = -1;

	private static string ComplianceText(string en, string ar) => Strings.IsRTL() ? ar : en;

	private static string ComplianceSettingsPath() => Path.Combine(Config.GetSysFolderPath(), "compliance.json");

	private static ComplianceSettings ComplianceSettingsSnapshot()
	{
		lock (complianceLock)
		{
			if (complianceSettings == null)
			{
				ComplianceSettings loaded = null;
				try
				{
					string path = ComplianceSettingsPath();
					if (File.Exists(path))
					{
						loaded = JsonConvert.DeserializeObject<ComplianceSettings>(File.ReadAllText(path));
					}
				}
				catch (Exception ex)
				{
					Utils.LogError("Compliance.Settings", ex);
				}
				complianceSettings = loaded ?? new ComplianceSettings();
			}
			return new ComplianceSettings
			{
				DetectKeywords = complianceSettings.DetectKeywords,
				AppendOptOutLine = complianceSettings.AppendOptOutLine,
				OptOutLine = complianceSettings.OptOutLine ?? ""
			};
		}
	}

	/// <summary>contacts.db for code that has no form (the campaign engine). Same file as ContactsDb().</summary>
	internal static ContactStore ComplianceStore()
	{
		lock (complianceLock)
		{
			return complianceStore ?? (complianceStore = new ContactStore(Path.Combine(Config.GetSysFolderPath(), "contacts.db")));
		}
	}

	/// <summary>Who must not be messaged now (opt-out list + block list). Cached; rebuilt after any opt-out change made in
	/// this app and at least every 30 s (block list edits, the Store edition, another process).</summary>
	internal static SendExclusions SendExclusionsCurrent()
	{
		lock (complianceLock)
		{
			if (complianceExclusions != null && complianceExclusionsVersion == complianceVersion && DateTime.UtcNow - complianceExclusionsAt < TimeSpan.FromSeconds(30))
			{
				return complianceExclusions;
			}
		}
		List<string> blockList;
		try
		{
			blockList = Config.getAllBlockListes() ?? new List<string>();
		}
		catch (Exception ex)
		{
			Utils.LogError("Compliance.BlockList", ex);
			blockList = new List<string>();
		}
		HashSet<string> optOuts;
		try
		{
			optOuts = ComplianceStore().OptOutKeySet();
		}
		catch (Exception ex)
		{
			// Never send to someone because the list could not be read: keep the last list we had.
			Utils.LogError("Compliance.OptOuts", ex);
			lock (complianceLock)
			{
				if (complianceExclusions != null)
				{
					return complianceExclusions;
				}
			}
			optOuts = new HashSet<string>();
		}
		SendExclusions built = new SendExclusions(blockList, optOuts, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		lock (complianceLock)
		{
			int version = complianceVersion;
			complianceExclusions = built;
			complianceExclusionsAt = DateTime.UtcNow;
			complianceExclusionsVersion = version;
		}
		return built;
	}

	internal static void ComplianceChanged()
	{
		lock (complianceLock)
		{
			complianceVersion++;
		}
	}

	/// <summary>The campaign message with the stop line (when switched on in Settings > Sending).</summary>
	internal static string ComplianceMessage(string message)
	{
		ComplianceSettings settings = ComplianceSettingsSnapshot();
		return OptOutLine.Append(message, settings.AppendOptOutLine, settings.OptOutLine);
	}

	/// <summary>The keyword of a reply that asks to stop, or null (also null when keyword detection is off).</summary>
	private static string ComplianceStopKeyword(string body)
	{
		return ComplianceSettingsSnapshot().DetectKeywords ? OptOutKeywords.Match(body) : null;
	}

	/// <summary>A one-to-one WhatsApp reply asked to stop: the sender goes on the opt-out list (both the phone number and,
	/// when WhatsApp showed the chat by its linked id, that id), logged with the keyword. Runs off the window thread.</summary>
	private void ComplianceRecordReplyOptOut(string number, string chatId, string keyword)
	{
		List<string> keys = new List<string>();
		string phoneKey = OptOutKeys.Key(number, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		if (phoneKey.Length > 0)
		{
			keys.Add(phoneKey);
		}
		string lidKey = WaJid.LidKey(chatId);
		if (lidKey.Length > 0 && !keys.Contains(lidKey))
		{
			keys.Add(lidKey);
		}
		if (keys.Count == 0)
		{
			return;
		}
		Task.Run(() =>
		{
			bool added = false;
			foreach (string key in keys)
			{
				added |= ComplianceStore().SetOptOut(key, true, "reply", keyword);
			}
			return added;
		}).ContinueWith(task =>
		{
			if (task.IsFaulted)
			{
				Utils.LogError("Compliance.ReplyOptOut", task.Exception?.GetBaseException());
				return;
			}
			ComplianceChanged();
			if (task.Result)
			{
				string shown = OptOutKeys.Display(keys[0]);
				Toast(shown + " asked to stop (\"" + keyword + "\"). They won't get campaign messages any more.",
					shown + " طلب إيقاف الرسائل («" + keyword + "»). لن تصله رسائل الحملات بعد الآن.", "info");
			}
		});
	}

	private WebCommandResult ExecuteComplianceCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "compliance.state":
			return new WebCommandResult { Data = ComplianceStateData() };
		case "compliance.save":
			return new WebCommandResult { Data = ComplianceSave(payload) };
		case "optout.list":
			return ComplianceOptOutList();
		case "optout.set":
			return ComplianceOptOutSet(payload);
		case "backup.create":
			return BackupCreate();
		case "backup.pick":
			return BackupPick();
		case "backup.restore":
			return BackupRestore(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object ComplianceStateData()
	{
		ComplianceSettings settings = ComplianceSettingsSnapshot();
		return new
		{
			detectKeywords = settings.DetectKeywords,
			appendOptOutLine = settings.AppendOptOutLine,
			optOutLine = settings.OptOutLine ?? "",
			defaultLineAr = OptOutLine.Arabic,
			defaultLineEn = OptOutLine.English,
			keywords = OptOutKeywords.Shown
		};
	}

	private object ComplianceSave(JObject payload)
	{
		lock (complianceLock)
		{
			ComplianceSettings current = complianceSettings ?? new ComplianceSettings();
			ComplianceSettings next = new ComplianceSettings
			{
				DetectKeywords = payload["detectKeywords"] != null ? payload.Value<bool>("detectKeywords") : current.DetectKeywords,
				AppendOptOutLine = payload["appendOptOutLine"] != null ? payload.Value<bool>("appendOptOutLine") : current.AppendOptOutLine,
				OptOutLine = current.OptOutLine ?? ""
			};
			if (payload["optOutLine"] != null)
			{
				string line = (payload.Value<string>("optOutLine") ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
				if (line.Length > OptOutLine.MaxCustomLength)
				{
					throw new InvalidOperationException(ComplianceText("Keep the stop line under 200 characters.", "اجعل سطر الإيقاف أقل من 200 حرف."));
				}
				if (line.Length > 0 && !OptOutKeywords.Mentions(line))
				{
					throw new InvalidOperationException(ComplianceText("The stop line must name a stop word, for example STOP or إلغاء.", "يجب أن يذكر سطر الإيقاف كلمة إيقاف، مثل إلغاء أو STOP."));
				}
				next.OptOutLine = line;
			}
			Utils.WriteAllTextAtomic(ComplianceSettingsPath(), JsonConvert.SerializeObject(next, Formatting.Indented));
			complianceSettings = next;
		}
		return ComplianceStateData();
	}

	private WebCommandResult ComplianceOptOutList()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				return await Task.Run(() =>
				{
					ContactStore store = ComplianceStore();
					List<OptOutEntry> entries = store.OptOutEntries();
					List<OptOutLogEntry> log = store.OptOutLog(100);
					return (object)new
					{
						count = entries.Count,
						items = entries.Select(entry => new { key = entry.Key, phone = OptOutKeys.Display(entry.Key), name = entry.Name, at = entry.At, source = entry.Source, detail = entry.Detail }).ToList(),
						log = log.Select(entry => new { phone = OptOutKeys.Display(entry.Key), action = entry.Action, at = entry.At, source = entry.Source, detail = entry.Detail }).ToList()
					};
				});
			}
		};
	}

	private WebCommandResult ComplianceOptOutSet(JObject payload)
	{
		bool optOut = payload.Value<bool?>("optOut") ?? true;
		string source = (payload.Value<string>("source") ?? "manual").Trim().ToLowerInvariant();
		if (source != "contacts" && source != "settings" && source != "manual")
		{
			source = "manual";
		}
		List<string> raw = (payload["phones"] as JArray)?.Select(token => Convert.ToString(token, CultureInfo.InvariantCulture)).Where(value => !string.IsNullOrWhiteSpace(value)).ToList() ?? new List<string>();
		if (raw.Count == 0)
		{
			throw new InvalidOperationException(ComplianceText("Choose at least one number.", "اختر رقمًا واحدًا على الأقل."));
		}
		if (raw.Count > 50000)
		{
			throw new InvalidOperationException(ComplianceText("Too many numbers at once (50,000 at most).", "عدد كبير من الأرقام دفعة واحدة (50,000 كحد أقصى)."));
		}
		string country = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		return new WebCommandResult
		{
			Async = async delegate
			{
				object result = await Task.Run(() =>
				{
					ContactStore store = ComplianceStore();
					int changed = 0;
					int invalid = 0;
					HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
					foreach (string value in raw)
					{
						string key = OptOutKeys.Key(value, country, autoPrefix);
						if (key.Length == 0)
						{
							invalid++;
							continue;
						}
						if (!done.Add(key))
						{
							continue;
						}
						if (store.SetOptOut(key, optOut, source, ""))
						{
							changed++;
						}
					}
					return (object)new { changed, invalid, total = done.Count, optOut, count = store.OptOutKeySet().Count };
				});
				ComplianceChanged();
				return result;
			}
		};
	}

	// ---- Backup and restore ------------------------------------------------------------------------------------------

	/// <summary>The files in a backup. Never: WhatsApp sessions, licence, Google sign-in (google.dat), AI keys.</summary>
	private static List<BackupItem> BackupItems()
	{
		string sys = Config.GetSysFolderPath();
		return new List<BackupItem>
		{
			new BackupItem("contacts.db", Path.Combine(sys, "contacts.db"), BackupKind.Sqlite),
			new BackupItem("contact-lists.json", Path.Combine(sys, "contact-lists.json"), BackupKind.Json),
			new BackupItem("templates.json", Path.Combine(sys, "templates.json"), BackupKind.Json),
			new BackupItem("auto-numbers.json", Path.Combine(sys, "auto-numbers.json"), BackupKind.Json),
			new BackupItem("compliance.json", Path.Combine(sys, "compliance.json"), BackupKind.Json),
			new BackupItem("safety.json", Path.Combine(sys, "safety.json"), BackupKind.Json),
			new BackupItem("inbox.json", Path.Combine(sys, "inbox.json"), BackupKind.Json),
			new BackupItem("saved-views.json", Path.Combine(sys, "saved-views.json"), BackupKind.Json),
			new BackupItem("auto-reply-rules.json", AppPaths.AutoReplyRulesFile, BackupKind.Json),
			new BackupItem("general-settings.json", Config.GetGeneralSettingsFilePath(), BackupKind.Json),
			new BackupItem("block-list.txt", Config.getBlocklistFile(), BackupKind.Text)
		};
	}

	private static string BackupFolder()
	{
		string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Yajes Plus", "Backups");
		Directory.CreateDirectory(folder);
		return folder;
	}

	private static string BackupVersion()
	{
		try
		{
			return new Version(Application.ProductVersion).ToString(3);
		}
		catch (Exception)
		{
			return Application.ProductVersion ?? "";
		}
	}

	private static string BackupErrorText(string code, string detail)
	{
		switch (code)
		{
		case "missing":
			return ComplianceText("That backup file can't be found.", "تعذر العثور على ملف النسخة الاحتياطية.");
		case "too-big":
		case "not-a-backup":
		case "no-manifest":
		case "bad-manifest":
		case "other-app":
			return ComplianceText("This isn't a Yajes Plus backup file. Nothing was changed.", "هذا ليس ملف نسخة احتياطية من يجيس بلس. لم يتغير شيء.");
		case "newer-format":
			return ComplianceText("This backup was made by a newer Yajes Plus. Update the app, then restore it. Nothing was changed.", "هذه النسخة من إصدار أحدث من يجيس بلس. حدّث التطبيق ثم استعدها. لم يتغير شيء.");
		case "empty":
			return ComplianceText("This backup has nothing in it. Nothing was changed.", "هذه النسخة الاحتياطية فارغة. لم يتغير شيء.");
		default:
			return ComplianceText("This backup file is damaged or was changed (" + detail + "). Nothing was changed.", "ملف النسخة الاحتياطية تالف أو معدّل (" + detail + "). لم يتغير شيء.");
		}
	}

	private WebCommandResult BackupCreate()
	{
		string name = "YajesPlus-backup-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture) + BackupArchive.Extension;
		string path;
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = ComplianceText("Save a backup", "حفظ نسخة احتياطية"),
			Filter = ComplianceText("Yajes Plus backup", "نسخة يجيس بلس الاحتياطية") + " (*" + BackupArchive.Extension + ")|*" + BackupArchive.Extension,
			FileName = name,
			AddExtension = true,
			DefaultExt = BackupArchive.Extension.TrimStart('.'),
			OverwritePrompt = true,
			RestoreDirectory = true
		}))
		{
			dialog.InitialDirectory = BackupFolder();
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true } };
			}
			path = dialog.FileName;
		}
		// The latest contacts change and saved numbers are written first, so they are in the backup.
		SyncContactsBlocking();
		InboxFlushNumbers();
		List<BackupItem> items = BackupItems();
		string version = BackupVersion();
		return new WebCommandResult
		{
			Async = async delegate
			{
				BackupManifest manifest = await Task.Run(() => BackupArchive.Create(path, items, version));
				return (object)new { cancelled = false, path, files = manifest.Entries.Count, size = new FileInfo(path).Length, names = manifest.Entries.Select(entry => entry.Name).ToList() };
			}
		};
	}

	/// <summary>Chooses a backup file and checks it (nothing is changed yet).</summary>
	private WebCommandResult BackupPick()
	{
		string path;
		using (OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
		{
			Title = ComplianceText("Choose a backup to restore", "اختر نسخة احتياطية لاستعادتها"),
			Filter = ComplianceText("Yajes Plus backup", "نسخة يجيس بلس الاحتياطية") + " (*" + BackupArchive.Extension + ")|*" + BackupArchive.Extension,
			CheckFileExists = true,
			Multiselect = false,
			RestoreDirectory = true
		}))
		{
			dialog.InitialDirectory = BackupFolder();
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true } };
			}
			path = dialog.FileName;
		}
		List<BackupItem> items = BackupItems();
		return new WebCommandResult
		{
			Async = async delegate
			{
				BackupCheck check = await Task.Run(() => BackupArchive.Inspect(path, items));
				if (!check.Ok)
				{
					throw new InvalidOperationException(BackupErrorText(check.Error, check.Detail));
				}
				return (object)new
				{
					cancelled = false,
					path,
					createdUtc = check.Manifest.CreatedUtc,
					appVersion = check.Manifest.AppVersion,
					files = check.Manifest.Entries.Count,
					names = check.Manifest.Entries.Select(entry => entry.Name).ToList()
				};
			}
		};
	}

	private WebCommandResult BackupRestore(JObject payload)
	{
		string path = (payload.Value<string>("path") ?? "").Trim();
		if (path.Length == 0 || !File.Exists(path))
		{
			throw new InvalidOperationException(BackupErrorText("missing", ""));
		}
		if (FindRunningCampaign() != null)
		{
			throw new InvalidOperationException(ComplianceText("A campaign is running. Stop it before you restore a backup.", "توجد حملة قيد التشغيل. أوقفها قبل استعادة النسخة الاحتياطية."));
		}
		List<BackupItem> items = BackupItems();
		BackupCheck check = BackupArchive.Inspect(path, items);
		if (!check.Ok)
		{
			throw new InvalidOperationException(BackupErrorText(check.Error, check.Detail));
		}
		// Write what is in memory now (so the safety backup has it), then stop the contacts list from writing over the
		// restored file until the app restarts.
		SyncContactsBlocking();
		InboxFlushNumbers();
		contactsPersistReady = false;
		string safety = Path.Combine(BackupFolder(), "before-restore-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture) + BackupArchive.Extension);
		string version = BackupVersion();
		return new WebCommandResult
		{
			Async = async delegate
			{
				for (int wait = 0; wait < 100 && contactsSyncRunning; wait++)
				{
					await Task.Delay(100);
				}
				List<string> restored;
				try
				{
					restored = await Task.Run(() => BackupArchive.Restore(path, items, safety, version));
				}
				catch (BackupException error)
				{
					contactsPersistReady = true;
					throw new InvalidOperationException(BackupErrorText(error.Code, error.Detail));
				}
				catch (Exception)
				{
					contactsPersistReady = true;
					throw;
				}
				lock (inboxNumbersLock)
				{
					inboxSavedNumbers = null;
					inboxNumbersDirty = false;
				}
				lock (complianceLock)
				{
					complianceSettings = null;
				}
				ComplianceChanged();
				BeginInvokeSafe(delegate { RestartAfterRestore(); });
				return (object)new { restored = restored.Count, names = restored, safetyBackup = safety, restarting = true };
			}
		};
	}

	/// <summary>Opens Yajes Plus again a few seconds after this window closes, so every screen reads the restored data.</summary>
	private void RestartAfterRestore()
	{
		try
		{
			string exe = Application.ExecutablePath;
			Process.Start(new ProcessStartInfo
			{
				FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
				Arguments = "/c ping -n 5 127.0.0.1 >nul & start \"\" \"" + exe + "\"",
				CreateNoWindow = true,
				UseShellExecute = false,
				WindowStyle = ProcessWindowStyle.Hidden
			});
		}
		catch (Exception ex)
		{
			Utils.LogError("Backup.Restart", ex);
		}
		Timer timer = new Timer { Interval = 1500 };
		timer.Tick += delegate
		{
			timer.Stop();
			timer.Dispose();
			trayExitRequested = true;
			Close();
		};
		timer.Start();
	}
}
