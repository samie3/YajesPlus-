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
	private sealed class SafetyLedgerEntry
	{
		public string Number { get; set; } = "";

		public string Name { get; set; } = "";

		public string LastSent { get; set; } = "";

		public int Count { get; set; }
	}

	private const int SafetyHistoryMaxNumbers = 20000;

	private const int SafetyStateRecentLimit = 100;

	private static readonly object safetyLock = new object();

	private static readonly bool safetyCommandsRegistered = RegisterToolCommands("safety.", (form, type, payload) => form.ExecuteSafetyCommand(type, payload));

	private JObject safetySettings;

	private JObject safetyHistory;

	private bool safetyLoaded;

	private static string SafetyText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string SafetySettingsPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "safety.json");
	}

	private static string SafetyHistoryPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "send-history.json");
	}

	private static string SafetyToday()
	{
		return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	private static string SafetyStamp(DateTime value)
	{
		return value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
	}

	private static DateTime? SafetyTryStamp(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}
		DateTime stamp;
		if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out stamp))
		{
			return null;
		}
		return stamp.ToUniversalTime();
	}

	private static string SafetyNormalizeNumber(string raw)
	{
		string value = (raw ?? "").Trim();
		if (value.Length == 0)
		{
			return "";
		}
		// 1.0.27: a linked id keeps its own key, so its digits never count as a phone number in the sent history.
		string lidKey = YajesPlus.Contacts.WaJid.LidKey(value);
		if (lidKey.Length > 0)
		{
			return lidKey;
		}
		int at = value.IndexOf('@');
		if (at >= 0)
		{
			value = value.Substring(0, at);
		}
		string digits = NumberCheckerDigitsOnly(value);
		if (digits.Length == 0)
		{
			return value.Trim().ToLowerInvariant();
		}
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return NumberCheckerNormalizeSaudiPhone(digits);
	}

	private static int SafetyInt(JToken token, int fallback)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return fallback;
		}
		int value;
		return int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : fallback;
	}

	private static bool SafetyBool(JToken token, bool fallback)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return fallback;
		}
		bool value;
		return bool.TryParse(token.ToString(), out value) ? value : fallback;
	}

	private static JObject SafetyDefaultSettings()
	{
		return new JObject
		{
			["paused"] = false,
			["cooldownEnabled"] = true,
			["cooldownDays"] = 14,
			["dailyCap"] = 80,
			["updatedAt"] = SafetyStamp(DateTime.UtcNow)
		};
	}

	private static JObject SafetyNormalizeSettings(JObject source)
	{
		JObject settings = SafetyDefaultSettings();
		if (source == null)
		{
			return settings;
		}
		settings["paused"] = SafetyBool(source["paused"], false);
		// 1.0.19 (owner, 21 Dec 2026): "Skip numbers already sent" is ON by default; the user can switch it off and that
		// choice is kept. (A round-3 build had flipped the default to off; that is undone here.)
		settings["cooldownChosen"] = SafetyBool(source["cooldownChosen"], false);
		settings["cooldownEnabled"] = SafetyBool(source["cooldownEnabled"], true);
		settings["cooldownDays"] = Math.Max(0, Math.Min(365, SafetyInt(source["cooldownDays"], 14)));
		settings["dailyCap"] = Math.Max(1, Math.Min(1000, SafetyInt(source["dailyCap"], 80)));
		string updatedAt = (source.Value<string>("updatedAt") ?? "").Trim();
		if (updatedAt.Length > 0)
		{
			settings["updatedAt"] = updatedAt;
		}
		return settings;
	}

	private static JObject SafetyNormalizeHistory(JObject source)
	{
		JObject history = new JObject { ["numbers"] = new JObject(), ["daily"] = new JObject() };
		if (source == null)
		{
			return history;
		}
		JObject numbers = (JObject)history["numbers"];
		if (source["numbers"] is JObject savedNumbers)
		{
			foreach (JProperty property in savedNumbers.Properties())
			{
				string key = SafetyNormalizeNumber(property.Name);
				if (key.Length == 0 || !(property.Value is JObject entry))
				{
					continue;
				}
				string lastSent = (entry.Value<string>("lastSent") ?? "").Trim();
				string name = (entry.Value<string>("name") ?? "").Trim();
				numbers[key] = new JObject
				{
					["lastSent"] = lastSent,
					["count"] = Math.Max(0, SafetyInt(entry["count"], 0)),
					["name"] = name.Length > 120 ? name.Substring(0, 120) : name
				};
			}
		}
		JObject daily = (JObject)history["daily"];
		if (source["daily"] is JObject savedDaily)
		{
			foreach (JProperty property in savedDaily.Properties())
			{
				int count = SafetyInt(property.Value, 0);
				if (count > 0)
				{
					daily[property.Name] = count;
				}
			}
		}
		if (source["daily_accounts"] is JObject savedAccounts)
		{
			// 1.0.23: sends per WhatsApp number per day (daily limit per number).
			history["daily_accounts"] = savedAccounts.DeepClone();
		}
		SafetyTrimHistory(numbers);
		return history;
	}

	private static void SafetyTrimHistory(JObject numbers)
	{
		if (numbers == null || numbers.Count <= SafetyHistoryMaxNumbers)
		{
			return;
		}
		List<JProperty> oldest = numbers.Properties()
			.OrderBy(property => SafetyEntryStamp(property.Value as JObject))
			.Take(numbers.Count - SafetyHistoryMaxNumbers)
			.ToList();
		foreach (JProperty property in oldest)
		{
			property.Remove();
		}
	}

	private static DateTime SafetyEntryStamp(JObject entry)
	{
		return SafetyTryStamp(entry?.Value<string>("lastSent")) ?? DateTime.MinValue;
	}

	private static void SafetyWriteAtomic(string path, string content)
	{
		string directory = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			File.WriteAllText(temp, content, new UTF8Encoding(false));
			if (!File.Exists(path))
			{
				File.Move(temp, path);
				return;
			}
			try
			{
				File.Replace(temp, path, null);
			}
			catch (Exception)
			{
				File.Delete(path);
				File.Move(temp, path);
			}
		}
		finally
		{
			try
			{
				if (File.Exists(temp))
				{
					File.Delete(temp);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	internal void SafetyEnsureLoaded()
	{
		if (safetyLoaded)
		{
			return;
		}
		lock (safetyLock)
		{
			if (safetyLoaded)
			{
				return;
			}
			try
			{
				string settingsPath = SafetySettingsPath();
				string historyPath = SafetyHistoryPath();
				bool settingsMissing = !File.Exists(settingsPath);
				JObject settings = null;
				JObject history = null;
				if (!settingsMissing)
				{
					try
					{
						settings = JObject.Parse(File.ReadAllText(settingsPath, Encoding.UTF8));
					}
					catch (Exception ex)
					{
						Utils.LogError("Safety", ex);
					}
				}
				if (File.Exists(historyPath))
				{
					try
					{
						history = JObject.Parse(File.ReadAllText(historyPath, Encoding.UTF8));
					}
					catch (Exception ex)
					{
						Utils.LogError("Safety", ex);
					}
				}
				safetySettings = SafetyNormalizeSettings(settings);
				safetyHistory = SafetyNormalizeHistory(history);
				safetyLoaded = true;
				if (settingsMissing)
				{
					try
					{
						SafetyPersistSettings();
					}
					catch (Exception ex)
					{
						Utils.LogError("Safety", ex);
					}
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("Safety", ex);
				safetySettings = SafetyNormalizeSettings(null);
				safetyHistory = SafetyNormalizeHistory(null);
				safetyLoaded = true;
			}
		}
	}

	private void SafetyPersistSettings()
	{
		if (safetySettings == null)
		{
			return;
		}
		SafetyWriteAtomic(SafetySettingsPath(), safetySettings.ToString(Formatting.Indented));
	}

	private void SafetyPersistHistory()
	{
		if (safetyHistory == null)
		{
			return;
		}
		SafetyWriteAtomic(SafetyHistoryPath(), safetyHistory.ToString(Formatting.Indented));
	}

	private int SafetyTodayCount()
	{
		JObject daily = safetyHistory?["daily"] as JObject;
		return daily == null ? 0 : Math.Max(0, SafetyInt(daily[SafetyToday()], 0));
	}

	private int SafetyDaysLeft(string key, int days)
	{
		if (days <= 0)
		{
			return 0;
		}
		JObject numbers = safetyHistory?["numbers"] as JObject;
		JObject entry = numbers?[key] as JObject;
		DateTime? last = SafetyTryStamp(entry?.Value<string>("lastSent"));
		if (!last.HasValue)
		{
			return 0;
		}
		double remaining = (last.Value.AddDays(days) - DateTime.UtcNow).TotalDays;
		return remaining <= 0 ? 0 : (int)Math.Ceiling(remaining);
	}

	private object SafetySnapshot()
	{
		SafetyEnsureLoaded();
		lock (safetyLock)
		{
			JObject settings = safetySettings ?? SafetyDefaultSettings();
			safetyHistory = safetyHistory ?? SafetyNormalizeHistory(null);
			JObject numbers = safetyHistory["numbers"] as JObject ?? new JObject();
			List<SafetyLedgerEntry> entries = numbers.Properties()
				.Select(property => new SafetyLedgerEntry
				{
					Number = property.Name,
					Name = (property.Value as JObject)?.Value<string>("name") ?? "",
					LastSent = (property.Value as JObject)?.Value<string>("lastSent") ?? "",
					Count = Math.Max(0, SafetyInt((property.Value as JObject)?["count"], 0))
				})
				.OrderByDescending(entry => SafetyTryStamp(entry.LastSent) ?? DateTime.MinValue)
				.ToList();
			List<object> recent = entries.Take(SafetyStateRecentLimit)
				.Select(entry => (object)new
				{
					number = entry.Number,
					name = entry.Name,
					lastSent = entry.LastSent,
					count = entry.Count
				})
				.ToList();
			return new
			{
				paused = SafetyBool(settings["paused"], false),
				cooldownEnabled = SafetyBool(settings["cooldownEnabled"], true),
				cooldownDays = Math.Max(0, Math.Min(365, SafetyInt(settings["cooldownDays"], 14))),
				dailyCap = Math.Max(1, Math.Min(1000, SafetyInt(settings["dailyCap"], 80))),
				updatedAt = settings.Value<string>("updatedAt") ?? "",
				sentToday = SafetyTodayCount(),
				uniqueNumbers = numbers.Count,
				today = SafetyToday(),
				lastSent = entries.Count > 0 ? entries[0].LastSent : "",
				recent = recent,
				settingsPath = SafetySettingsPath(),
				historyPath = SafetyHistoryPath()
			};
		}
	}

	private static int SafetyValidateRange(JToken token, int min, int max, string en, string ar)
	{
		int value;
		if (token == null || token.Type == JTokenType.Null || !int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < min || value > max)
		{
			throw new InvalidOperationException(SafetyText(en, ar));
		}
		return value;
	}

	private object SafetySetPaused(bool paused)
	{
		SafetyEnsureLoaded();
		lock (safetyLock)
		{
			JObject settings = safetySettings ?? SafetyNormalizeSettings(null);
			settings["paused"] = paused;
			settings["updatedAt"] = SafetyStamp(DateTime.UtcNow);
			safetySettings = settings;
			SafetyPersistSettings();
		}
		return SafetySnapshot();
	}

	private WebCommandResult SafetyExport()
	{
		SafetyEnsureLoaded();
		List<SafetyLedgerEntry> entries;
		lock (safetyLock)
		{
			JObject numbers = safetyHistory?["numbers"] as JObject ?? new JObject();
			entries = numbers.Properties()
				.Select(property => new SafetyLedgerEntry
				{
					Number = property.Name,
					Name = (property.Value as JObject)?.Value<string>("name") ?? "",
					LastSent = (property.Value as JObject)?.Value<string>("lastSent") ?? "",
					Count = Math.Max(0, SafetyInt((property.Value as JObject)?["count"], 0))
				})
				.OrderByDescending(entry => SafetyTryStamp(entry.LastSent) ?? DateTime.MinValue)
				.ToList();
		}
		if (entries.Count == 0)
		{
			throw new InvalidOperationException(SafetyText("The send history is empty. Nothing to export.", "سجل الإرسال فارغ. لا يوجد ما يُصدَّر."));
		}
		string path;
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = SafetyText("Export send history", "تصدير سجل الإرسال"),
			Filter = SafetyText("CSV file (*.csv)|*.csv", "ملف CSV (*.csv)|*.csv"),
			FileName = "yajes-send-history-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv",
			DefaultExt = "csv",
			AddExtension = true,
			OverwritePrompt = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", exported = 0 } };
			}
			path = dialog.FileName;
		}
		string[] headers =
		{
			SafetyText("Number", "الرقم"),
			SafetyText("Name", "الاسم"),
			SafetyText("Last sent", "آخر إرسال"),
			SafetyText("Count", "العدد")
		};
		using (StreamWriter writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
		{
			writer.WriteLine(string.Join(",", headers.Select(CsvEscape)));
			foreach (SafetyLedgerEntry entry in entries)
			{
				writer.WriteLine(string.Join(",", new[]
				{
					CsvEscape(entry.Number),
					CsvEscape(entry.Name),
					CsvEscape(entry.LastSent),
					CsvEscape(entry.Count.ToString(CultureInfo.InvariantCulture))
				}));
			}
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = entries.Count } };
	}

	private WebCommandResult ExecuteSafetyCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch (type)
		{
		case "safety.state":
			return new WebCommandResult { Data = SafetySnapshot() };
		case "safety.save":
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyNormalizeSettings(null);
				if (payload["cooldownEnabled"] != null)
				{
					settings["cooldownEnabled"] = SafetyBool(payload["cooldownEnabled"], true);
					settings["cooldownChosen"] = true;
				}
				if (payload["cooldownDays"] != null)
				{
					settings["cooldownDays"] = SafetyValidateRange(payload["cooldownDays"], 0, 365,
						"Cooldown days must be a whole number between 0 and 365.",
						"يجب أن تكون أيام التهدئة رقمًا صحيحًا بين 0 و365.");
				}
				if (payload["dailyCap"] != null)
				{
					settings["dailyCap"] = SafetyValidateRange(payload["dailyCap"], 1, 1000,
						"Daily cap must be a whole number between 1 and 1000.",
						"يجب أن يكون الحد اليومي رقمًا صحيحًا بين 1 و1000.");
				}
				settings["updatedAt"] = SafetyStamp(DateTime.UtcNow);
				safetySettings = settings;
				SafetyPersistSettings();
			}
			return new WebCommandResult { Data = SafetySnapshot() };
		}
		case "safety.pause-all":
			return new WebCommandResult { Data = SafetySetPaused(true) };
		case "safety.resume-all":
			return new WebCommandResult { Data = SafetySetPaused(false) };
		case "safety.clear-history":
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				safetyHistory = SafetyNormalizeHistory(null);
				SafetyPersistHistory();
			}
			return new WebCommandResult { Data = SafetySnapshot() };
		}
		case "safety.record-send":
		{
			string number = payload.Value<string>("number") ?? "";
			string key = SafetyNormalizeNumber(number);
			if (key.Length == 0)
			{
				throw new InvalidOperationException(SafetyText("Enter a number first.", "أدخل رقمًا أولًا."));
			}
			SendGuardRecord(number, payload.Value<string>("name") ?? "");
			return new WebCommandResult { Data = new { ok = true, number = key } };
		}
		case "safety.check-number":
		{
			string key = SafetyNormalizeNumber(payload.Value<string>("number"));
			if (key.Length == 0)
			{
				throw new InvalidOperationException(SafetyText("Enter a number first.", "أدخل رقمًا أولًا."));
			}
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyNormalizeSettings(null);
				JObject numbers = safetyHistory?["numbers"] as JObject;
				JObject entry = numbers?[key] as JObject;
				string lastSent = entry?.Value<string>("lastSent") ?? "";
				bool paused = SafetyBool(settings["paused"], false);
				bool cooldownEnabled = SafetyBool(settings["cooldownEnabled"], true);
				int cooldownDays = Math.Max(0, Math.Min(365, SafetyInt(settings["cooldownDays"], 14)));
				int daysLeft = cooldownEnabled ? SafetyDaysLeft(key, cooldownDays) : 0;
				bool blocked = paused || daysLeft > 0;
				string reason = "";
				if (paused)
				{
					reason = SafetyText("All automation is paused in the Safety Center.", "تم إيقاف كل الأتمتة مؤقتًا من مركز الأمان.");
				}
				else if (daysLeft > 0)
				{
					reason = SafetyText(
						"This number was messaged within the last " + cooldownDays + " days. Cooldown has " + daysLeft + " day" + (daysLeft == 1 ? "" : "s") + " left.",
						"تمت مراسلة هذا الرقم خلال آخر " + cooldownDays + " يومًا. يتبقى في التهدئة " + daysLeft + " يوم.");
				}
				return new WebCommandResult
				{
					Data = new
					{
						blocked = blocked,
						reason = reason,
						lastSent = lastSent,
						daysLeft = daysLeft,
						number = key
					}
				};
			}
		}
		case "safety.export":
			return SafetyExport();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>1.0.18: Settings > Sending "Skip numbers already sent" is the Safety Center cooldown (one setting, two
	/// places): on = numbers messaged in the last <see cref="SkipSentDays"/> days are skipped; off = they can be sent to
	/// again. On by default (owner decision, 21 Dec 2026); the user can switch it off.</summary>
	internal bool SkipSentEnabled()
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				return SafetyBool((safetySettings ?? SafetyDefaultSettings())["cooldownEnabled"], true);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return true;
		}
	}

	internal int SkipSentDays()
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				return Math.Max(0, Math.Min(365, SafetyInt((safetySettings ?? SafetyDefaultSettings())["cooldownDays"], 14)));
			}
		}
		catch (Exception)
		{
			return 14;
		}
	}

	internal void SetSkipSent(bool enabled)
	{
		SafetyEnsureLoaded();
		lock (safetyLock)
		{
			JObject settings = safetySettings ?? SafetyNormalizeSettings(null);
			settings["cooldownEnabled"] = enabled;
			settings["cooldownChosen"] = true;
			settings["updatedAt"] = SafetyStamp(DateTime.UtcNow);
			safetySettings = settings;
			SafetyPersistSettings();
		}
	}

	internal bool SendGuardIsPaused()
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				return SafetyBool(settings["paused"], false);
			}
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal bool SendGuardIsBlocked(string number)
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				if (SafetyBool(settings["paused"], false))
				{
					return true;
				}
				if (!SafetyBool(settings["cooldownEnabled"], true))
				{
					return false;
				}
				string key = SafetyNormalizeNumber(number);
				if (key.Length == 0)
				{
					return false;
				}
				int cooldownDays = Math.Max(0, Math.Min(365, SafetyInt(settings["cooldownDays"], 14)));
				return SafetyDaysLeft(key, cooldownDays) > 0;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return false;
		}
	}

	internal string SendGuardReason(string number)
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				if (SafetyBool(settings["paused"], false))
				{
					return SafetyText("All automation is paused in the Safety Center.", "تم إيقاف كل الأتمتة مؤقتًا من مركز الأمان.");
				}
				if (!SafetyBool(settings["cooldownEnabled"], true))
				{
					return "";
				}
				string key = SafetyNormalizeNumber(number);
				if (key.Length == 0)
				{
					return "";
				}
				int cooldownDays = Math.Max(0, Math.Min(365, SafetyInt(settings["cooldownDays"], 14)));
				int daysLeft = SafetyDaysLeft(key, cooldownDays);
				if (daysLeft <= 0)
				{
					return "";
				}
				return SafetyText(
					"This number was messaged within the last " + cooldownDays + " days. Cooldown has " + daysLeft + " day" + (daysLeft == 1 ? "" : "s") + " left.",
					"تمت مراسلة هذا الرقم خلال آخر " + cooldownDays + " يومًا. يتبقى في التهدئة " + daysLeft + " يوم.");
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return "";
		}
	}

	/// <summary>Records one CONFIRMED send: the recipient's cooldown and the day's count (per sending account when
	/// known). 1.0.23: called only after the message was sent, never before.</summary>
	internal void SendGuardRecord(string number, string name, string accountId = null)
	{
		try
		{
			SafetyEnsureLoaded();
			string key = SafetyNormalizeNumber(number);
			if (key.Length == 0)
			{
				return;
			}
			lock (safetyLock)
			{
				safetyHistory = safetyHistory ?? SafetyNormalizeHistory(null);
				SendLedger.RecordCooldown(safetyHistory, key, name, DateTime.UtcNow);
				SendLedger.CountSend(safetyHistory, SafetyToday(), accountId ?? SendLedger.NoAccount);
				SafetyTrimHistory(safetyHistory["numbers"] as JObject);
				SafetyPersistHistory();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
		}
	}

	/// <summary>1.0.23: only the recipient's cooldown (not the global pause, which holds a run instead of skipping).</summary>
	internal bool SendGuardInCooldown(string number)
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				if (!SafetyBool(settings["cooldownEnabled"], true))
				{
					return false;
				}
				string key = SafetyNormalizeNumber(number);
				int cooldownDays = Math.Max(0, Math.Min(365, SafetyInt(settings["cooldownDays"], 14)));
				return key.Length > 0 && SafetyDaysLeft(key, cooldownDays) > 0;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return false;
		}
	}

	internal int SendGuardDailyCap()
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				return Math.Max(1, Math.Min(1000, SafetyInt(settings["dailyCap"], 80)));
			}
		}
		catch (Exception)
		{
			return 80;
		}
	}

	/// <summary>1.0.23: messages this WhatsApp account may still send today (daily limit per number). Sends of the day
	/// without an account count against every account.</summary>
	internal int SendGuardAccountRemaining(string accountId)
	{
		try
		{
			int cap = SendGuardDailyCap();
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				return SendLedger.Remaining(safetyHistory ?? SafetyNormalizeHistory(null), SafetyToday(), accountId ?? "", cap);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return 0;
		}
	}

	internal int SendGuardAccountSentToday(string accountId)
	{
		try
		{
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				return SendLedger.AccountTodayCount(safetyHistory ?? SafetyNormalizeHistory(null), SafetyToday(), accountId ?? "");
			}
		}
		catch (Exception)
		{
			return 0;
		}
	}

	/// <summary>Daily limit reached: for one account when given (1.0.23, limit per number), else for the whole day.</summary>
	internal bool SendGuardDailyCapReached(string accountId = null)
	{
		try
		{
			if (!string.IsNullOrEmpty(accountId))
			{
				return SendGuardAccountRemaining(accountId) <= 0;
			}
			SafetyEnsureLoaded();
			lock (safetyLock)
			{
				JObject settings = safetySettings ?? SafetyDefaultSettings();
				int dailyCap = Math.Max(1, Math.Min(1000, SafetyInt(settings["dailyCap"], 80)));
				return SafetyTodayCount() >= dailyCap;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Safety", ex);
			return false;
		}
	}
}
