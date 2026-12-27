using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;
using WaAutoReplyBot.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private sealed class InboxSettingsModel
	{
		[JsonProperty("enabled")]
		public bool Enabled { get; set; }

		[JsonProperty("aiEnabled")]
		public bool AiEnabled { get; set; }

		[JsonProperty("cooldownDays")]
		public int CooldownDays { get; set; } = 14;

		[JsonProperty("autoSave")]
		public bool AutoSave { get; set; } = true;

		[JsonProperty("quietFrom")]
		public string QuietFrom { get; set; } = "";

		[JsonProperty("quietTo")]
		public string QuietTo { get; set; } = "";

		[JsonProperty("maxPerHour")]
		public int MaxPerHour { get; set; } = 30;

		[JsonProperty("replyToGroups")]
		public bool ReplyToGroups { get; set; }

		[JsonProperty("voiceReply")]
		public bool VoiceReply { get; set; }
	}

	private sealed class InboxStateModel
	{
		[JsonProperty("recentIds")]
		public List<string> RecentIds { get; set; } = new List<string>();

		[JsonProperty("lastReplies")]
		public Dictionary<string, string> LastReplies { get; set; } = new Dictionary<string, string>();

		[JsonProperty("replies")]
		public long Replies { get; set; }

		[JsonProperty("aiReplies")]
		public long AiReplies { get; set; }

		[JsonProperty("polls")]
		public long Polls { get; set; }

		[JsonProperty("errors")]
		public long Errors { get; set; }

		[JsonProperty("lastPoll")]
		public string LastPoll { get; set; } = "";

		[JsonProperty("lastReply")]
		public string LastReply { get; set; } = "";

		[JsonProperty("lastError")]
		public string LastError { get; set; } = "";

		[JsonProperty("repliesDay")]
		public string RepliesDay { get; set; } = "";

		[JsonProperty("repliesToday")]
		public long RepliesToday { get; set; }
	}

	private const int InboxSeenLimit = 1000;

	private const int InboxPersistedIds = 500;

	private const int InboxHistoryLimit = 40;

	private static readonly bool inboxCommandsRegistered = RegisterToolCommands("inbox.", (form, type, payload) => form.ExecuteInboxCommand(type, payload));

	private readonly object inboxLock = new object();

	private readonly HashSet<string> inboxSeenIds = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<string> inboxSeenOrder = new List<string>();

	private readonly Dictionary<string, List<string>> inboxChatHistory = new Dictionary<string, List<string>>(StringComparer.Ordinal);

	private readonly Dictionary<string, string> inboxNameCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly Dictionary<string, string> inboxLidCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly HashSet<string> inboxVoiceFailures = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<DateTime> inboxReplyWindow = new List<DateTime>();

	private System.Windows.Forms.Timer inboxTimer;

	private InboxStateModel inboxState;

	private InboxSettingsModel inboxSettings;

	private int inboxPolling;

	private bool inboxStateDirty;

	private DateTime inboxLastStateSave = DateTime.MinValue;

	private DateTime inboxOwnNumberStamp = DateTime.MinValue;

	private string inboxOwnNumber = "";

	private string inboxLastError = "";

	private string inboxLastLoggedMessage = "";

	private DateTime inboxLastLoggedAt = DateTime.MinValue;

	private int inboxNameLookupBudget;

	private static string InboxText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	internal static string EscapeJsTemplate(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		StringBuilder builder = new StringBuilder(value.Length + 8);
		for (int index = 0; index < value.Length; index++)
		{
			char character = value[index];
			switch (character)
			{
			case '\\':
				builder.Append("\\\\");
				break;
			case '`':
				builder.Append("\\`");
				break;
			case '$':
				builder.Append(index + 1 < value.Length && value[index + 1] == '{' ? "\\$" : "$");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\u2028':
				builder.Append("\\u2028");
				break;
			case '\u2029':
				builder.Append("\\u2029");
				break;
			default:
				builder.Append(character);
				break;
			}
		}
		return builder.ToString();
	}

	internal static string EscapeJsSingleQuote(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		StringBuilder builder = new StringBuilder(value.Length + 8);
		foreach (char character in value)
		{
			switch (character)
			{
			case '\\':
				builder.Append("\\\\");
				break;
			case '\'':
				builder.Append("\\'");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\n':
				builder.Append("\\n");
				break;
			case '\u2028':
				builder.Append("\\u2028");
				break;
			case '\u2029':
				builder.Append("\\u2029");
				break;
			default:
				builder.Append(character);
				break;
			}
		}
		return builder.ToString();
	}

	internal static ButtonHolderModel EscapeButtonHolder(ButtonHolderModel holder)
	{
		if (holder == null)
		{
			return null;
		}
		ButtonHolderModel escaped = new ButtonHolderModel
		{
			Id = holder.Id,
			title = EscapeJsTemplate(holder.title),
			footer = EscapeJsTemplate(holder.footer),
			buttonType = holder.buttonType,
			editMode = holder.editMode,
			buttons = new List<ButtonsModel>()
		};
		if (holder.buttons != null)
		{
			foreach (ButtonsModel button in holder.buttons)
			{
				if (button == null)
				{
					escaped.buttons.Add(null);
					continue;
				}
				escaped.buttons.Add(new ButtonsModel
				{
					id = button.id,
					text = EscapeJsSingleQuote(button.text),
					url = EscapeJsSingleQuote(button.url),
					phoneNumber = EscapeJsSingleQuote(button.phoneNumber),
					editMode = button.editMode,
					buttonTypeEnum = button.buttonTypeEnum
				});
			}
		}
		return escaped;
	}

	private static string InboxSettingsPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "inbox.json");
	}

	private static string InboxStatePath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "inbox-state.json");
	}

	private static void InboxWriteFileAtomic(string path, string content)
	{
		string directory = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		string temp = path + ".tmp";
		File.WriteAllText(temp, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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

	private static bool InboxTryParseStamp(string value, out DateTime stamp)
	{
		return DateTime.TryParse(value ?? "", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out stamp);
	}

	private static string InboxStamp(DateTime value)
	{
		return value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
	}

	private static string InboxCleanTime(string value)
	{
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		if (!DateTime.TryParseExact(text, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
		{
			return "";
		}
		return parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
	}

	private static string InboxNormalizeNumber(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		// 1.0.27: a linked id ("...@lid", "lid:..."), a group, a channel or a broadcast list is not a phone number. Up to
		// 1.0.26 everything after "@" was cut off here, so "136322379415602@lid" became "+136322379415602".
		YajesPlus.Contacts.WaJidKind kind = YajesPlus.Contacts.WaJid.Kind(text);
		if (kind != YajesPlus.Contacts.WaJidKind.Phone && kind != YajesPlus.Contacts.WaJidKind.Other)
		{
			return "";
		}
		string normalized = PhoneRules.NormalizeNumber(text);
		int at = normalized.IndexOf('@');
		if (at >= 0)
		{
			normalized = normalized.Substring(0, at);
		}
		int device = normalized.IndexOf(':');
		if (device >= 0)
		{
			normalized = normalized.Substring(0, device);
		}
		StringBuilder digits = new StringBuilder(normalized.Length);
		foreach (char character in normalized)
		{
			if (character >= '0' && character <= '9')
			{
				digits.Append(character);
			}
		}
		if (digits.Length < 5 || digits.Length > 15)
		{
			return "";
		}
		return "+" + digits;
	}

	private static string InboxStripBase64(string value)
	{
		string text = (value ?? "").Trim();
		int comma = text.IndexOf("base64,", StringComparison.OrdinalIgnoreCase);
		if (comma >= 0 && text.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(comma + 7);
		}
		return text.Replace("\r", "").Replace("\n", "").Trim();
	}

	private static string InboxSafeFilePart(string value)
	{
		string text = value ?? "";
		StringBuilder builder = new StringBuilder(text.Length);
		foreach (char character in text)
		{
			builder.Append(char.IsLetterOrDigit(character) || character == '-' || character == '_' ? character : '_');
		}
		string result = builder.ToString();
		if (result.Length > 60)
		{
			result = result.Substring(0, 60);
		}
		return result.Length == 0 ? "message" : result;
	}

	private void InboxLogError(Exception ex)
	{
		string message = ex?.Message ?? "";
		DateTime now = DateTime.UtcNow;
		if (message.Length > 0 && string.Equals(message, inboxLastLoggedMessage, StringComparison.Ordinal) && (now - inboxLastLoggedAt).TotalMinutes < 5)
		{
			return;
		}
		inboxLastLoggedMessage = message;
		inboxLastLoggedAt = now;
		Utils.LogError("Inbox", ex);
	}

	private void InboxNoteError(string message)
	{
		string text = (message ?? "").Trim();
		if (text.Length > 500)
		{
			text = text.Substring(0, 500);
		}
		inboxLastError = text;
		lock (inboxLock)
		{
			if (inboxState == null)
			{
				return;
			}
			inboxState.Errors++;
			inboxState.LastError = text;
			inboxStateDirty = true;
		}
	}

	private InboxSettingsModel InboxCreateSettings()
	{
		return new InboxSettingsModel
		{
			Enabled = false,
			AiEnabled = false,
			CooldownDays = 14,
			AutoSave = true,
			QuietFrom = "",
			QuietTo = "",
			MaxPerHour = 30,
			ReplyToGroups = false,
			VoiceReply = false
		};
	}

	private InboxSettingsModel InboxEnsureSettingsLocked()
	{
		if (inboxSettings != null)
		{
			return inboxSettings;
		}
		InboxSettingsModel model = InboxCreateSettings();
		try
		{
			string path = InboxSettingsPath();
			if (File.Exists(path))
			{
				string json = File.ReadAllText(path, Encoding.UTF8);
				if (!string.IsNullOrWhiteSpace(json))
				{
					InboxSettingsModel saved = JsonConvert.DeserializeObject<InboxSettingsModel>(json);
					if (saved != null)
					{
						model = saved;
					}
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
		if (model.CooldownDays < 0)
		{
			model.CooldownDays = 0;
		}
		if (model.CooldownDays > 365)
		{
			model.CooldownDays = 365;
		}
		if (model.MaxPerHour < 0)
		{
			model.MaxPerHour = 0;
		}
		if (model.MaxPerHour > 600)
		{
			model.MaxPerHour = 600;
		}
		model.QuietFrom = InboxCleanTime(model.QuietFrom);
		model.QuietTo = InboxCleanTime(model.QuietTo);
		inboxSettings = model;
		return inboxSettings;
	}

	private InboxSettingsModel InboxSettingsSnapshot()
	{
		lock (inboxLock)
		{
			InboxSettingsModel source = InboxEnsureSettingsLocked();
			return new InboxSettingsModel
			{
				Enabled = source.Enabled,
				AiEnabled = source.AiEnabled,
				CooldownDays = source.CooldownDays,
				AutoSave = source.AutoSave,
				QuietFrom = source.QuietFrom,
				QuietTo = source.QuietTo,
				MaxPerHour = source.MaxPerHour,
				ReplyToGroups = source.ReplyToGroups,
				VoiceReply = source.VoiceReply
			};
		}
	}

	private void InboxSaveSettingsFileLocked()
	{
		InboxSettingsModel model = InboxEnsureSettingsLocked();
		InboxWriteFileAtomic(InboxSettingsPath(), JsonConvert.SerializeObject(model, Formatting.Indented));
	}

	private void InboxUpdateEnabled(bool enabled)
	{
		lock (inboxLock)
		{
			InboxEnsureSettingsLocked().Enabled = enabled;
			InboxSaveSettingsFileLocked();
		}
	}

	private void InboxEnsureStateLoadedLocked()
	{
		if (inboxState != null)
		{
			return;
		}
		InboxStateModel state = null;
		try
		{
			string path = InboxStatePath();
			if (File.Exists(path))
			{
				string json = File.ReadAllText(path, Encoding.UTF8);
				if (!string.IsNullOrWhiteSpace(json))
				{
					state = JsonConvert.DeserializeObject<InboxStateModel>(json);
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
		if (state == null)
		{
			state = new InboxStateModel();
		}
		if (state.RecentIds == null)
		{
			state.RecentIds = new List<string>();
		}
		if (state.LastReplies == null)
		{
			state.LastReplies = new Dictionary<string, string>();
		}
		inboxState = state;
		foreach (string id in state.RecentIds)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				continue;
			}
			if (inboxSeenIds.Add(id))
			{
				inboxSeenOrder.Add(id);
			}
		}
		while (inboxSeenOrder.Count > InboxSeenLimit)
		{
			string oldest = inboxSeenOrder[0];
			inboxSeenOrder.RemoveAt(0);
			inboxSeenIds.Remove(oldest);
		}
		DateTime now = DateTime.UtcNow;
		foreach (KeyValuePair<string, string> entry in state.LastReplies)
		{
			if (InboxTryParseStamp(entry.Value, out DateTime stamp) && now - stamp < TimeSpan.FromHours(1) && now - stamp > TimeSpan.Zero)
			{
				inboxReplyWindow.Add(stamp);
			}
		}
	}

	private void InboxEnsureStateLoaded()
	{
		lock (inboxLock)
		{
			InboxEnsureStateLoadedLocked();
		}
	}

	private static DateTime InboxStampValue(string value)
	{
		return InboxTryParseStamp(value, out DateTime stamp) ? stamp : DateTime.MinValue;
	}

	private void InboxPruneRepliesLocked()
	{
		if (inboxState.LastReplies.Count == 0)
		{
			return;
		}
		DateTime now = DateTime.UtcNow;
		List<string> stale = inboxState.LastReplies
			.Where(entry => now - InboxStampValue(entry.Value) > TimeSpan.FromDays(365))
			.Select(entry => entry.Key)
			.ToList();
		foreach (string key in stale)
		{
			inboxState.LastReplies.Remove(key);
		}
		if (inboxState.LastReplies.Count <= 5000)
		{
			return;
		}
		inboxState.LastReplies = inboxState.LastReplies
			.OrderByDescending(entry => InboxStampValue(entry.Value))
			.Take(5000)
			.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
	}

	private void InboxPersistState(bool force)
	{
		lock (inboxLock)
		{
			if (inboxState == null)
			{
				return;
			}
			if (!force && !inboxStateDirty)
			{
				return;
			}
			if (!force && (DateTime.UtcNow - inboxLastStateSave).TotalSeconds < 15)
			{
				return;
			}
			int start = Math.Max(0, inboxSeenOrder.Count - InboxPersistedIds);
			inboxState.RecentIds = inboxSeenOrder.Skip(start).ToList();
			InboxPruneRepliesLocked();
			try
			{
				InboxWriteFileAtomic(InboxStatePath(), JsonConvert.SerializeObject(inboxState, Formatting.Indented));
				inboxStateDirty = false;
				inboxLastStateSave = DateTime.UtcNow;
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
			}
		}
	}

	internal void InboxEnsureStarted()
	{
		try
		{
			if (IsHandleCreated && InvokeRequired)
			{
				BeginInvoke((System.Windows.Forms.MethodInvoker)InboxEnsureStarted);
				return;
			}
		}
		catch (Exception)
		{
		}
		if (inboxTimer != null)
		{
			try
			{
				if (!inboxTimer.Enabled)
				{
					inboxTimer.Start();
				}
				return;
			}
			catch (ObjectDisposedException)
			{
				inboxTimer = null;
			}
		}
		inboxTimer = new System.Windows.Forms.Timer
		{
			Interval = 5000
		};
		inboxTimer.Tick += InboxTimerTick;
		inboxTimer.Start();
	}

	private async void InboxTimerTick(object sender, EventArgs e)
	{
		try
		{
			if (IsDisposed)
			{
				if (inboxTimer != null)
				{
					inboxTimer.Stop();
				}
				return;
			}
			await InboxPollAsync(false);
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxNoteError(ex.Message);
		}
	}

	private WebView2 InboxResolveView()
	{
		// 1.0.23: the account chosen for auto reply (primary by default), not whichever window is current.
		WebView2 view = AccountViewFor("autoReply");
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			return null;
		}
		return view;
	}

	private async Task InboxPollAsync(bool manual)
	{
		if (manual)
		{
			for (int attempt = 0; attempt < 20 && Volatile.Read(ref inboxPolling) == 1; attempt++)
			{
				await Task.Delay(500);
			}
		}
		if (Interlocked.CompareExchange(ref inboxPolling, 1, 0) != 0)
		{
			return;
		}
		try
		{
			InboxEnsureStateLoaded();
			WebView2 view = InboxResolveView();
			if (view == null)
			{
				return;
			}
			bool injected;
			try
			{
				injected = await WPPHelper.isWPPinjected(view);
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
				return;
			}
			if (!injected)
			{
				try
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(1000);
					injected = await WPPHelper.isWPPinjected(view);
				}
				catch (Exception ex)
				{
					InboxLogError(ex);
					return;
				}
			}
			if (!injected)
			{
				return;
			}
			List<UnReadMessagesModel> messages;
			try
			{
				messages = await InboxFetchUnreadFastAsync(view);
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
				messages = null;
			}
			if (messages == null)
			{
				try
				{
					messages = await Task.Run(() => WPPHelper.GetAllUnreadMessages2(view));
				}
				catch (Exception ex)
				{
					InboxLogError(ex);
					InboxNoteError(ex.Message);
					return;
				}
			}
			lock (inboxLock)
			{
				if (inboxState != null)
				{
					inboxState.Polls++;
					inboxState.LastPoll = InboxStamp(DateTime.UtcNow);
					inboxState.LastError = "";
					inboxStateDirty = true;
				}
				inboxLastError = "";
			}
			if (messages != null)
			{
				inboxNameLookupBudget = 3;
				int processed = 0;
				foreach (UnReadMessagesModel message in messages)
				{
					if (message == null || string.IsNullOrWhiteSpace(message.id))
					{
						continue;
					}
					if (processed >= 12)
					{
						break;
					}
					await InboxProcessMessageAsync(view, message);
					processed++;
					await Task.Delay(1);
				}
			}
			InboxPersistState(manual);
			InboxFlushNumbers();
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxNoteError(ex.Message);
		}
		finally
		{
			Interlocked.Exchange(ref inboxPolling, 0);
		}
	}

	private async Task<List<UnReadMessagesModel>> InboxFetchUnreadFastAsync(WebView2 view)
	{
		string script = "(async () => { try { if (typeof FMARK === 'undefined' || !FMARK.getUnreadChats) return 'no-fmark'; const messages = await FMARK.getUnreadChats();"
			+ " const out = (messages || []).map(m => { const id = m && m.id ? String(m.id) : '';"
			+ " return { id: id, body: (m && m.body) || '', chatId: (m && m.chatId) || '', isPoll: !!(m && m.isPoll) }; }).filter(m => m.id);"
			+ " return JSON.stringify(out); } catch (e) { return 'error'; } })()";
		Task<string> run = view.ExecuteScriptAsync(script);
		if (await Task.WhenAny(run, Task.Delay(15000)) != run)
		{
			return new List<UnReadMessagesModel>();
		}
		string raw = await run;
		JToken token;
		try
		{
			token = JToken.Parse(raw);
		}
		catch (Exception)
		{
			return new List<UnReadMessagesModel>();
		}
		if (token.Type == JTokenType.String)
		{
			string text = token.Value<string>() ?? "";
			if (text == "no-fmark")
			{
				return null;
			}
			if (text == "error")
			{
				return new List<UnReadMessagesModel>();
			}
			try
			{
				token = JToken.Parse(text);
			}
			catch (Exception)
			{
				return new List<UnReadMessagesModel>();
			}
		}
		JArray array = token as JArray;
		if (array == null)
		{
			return new List<UnReadMessagesModel>();
		}
		List<UnReadMessagesModel> result = new List<UnReadMessagesModel>();
		foreach (JToken item in array)
		{
			JObject row = item as JObject;
			if (row == null)
			{
				continue;
			}
			result.Add(new UnReadMessagesModel
			{
				id = row.Value<string>("id") ?? "",
				body = row.Value<string>("body") ?? "",
				chatId = row.Value<string>("chatId") ?? "",
				isPoll = row.Value<bool?>("isPoll") ?? false
			});
		}
		return result;
	}

	private async Task InboxProcessMessageAsync(WebView2 view, UnReadMessagesModel message)
	{
		string id = (message.id ?? "").Trim();
		if (id.Length == 0)
		{
			return;
		}
		bool fresh;
		lock (inboxLock)
		{
			InboxEnsureStateLoadedLocked();
			fresh = inboxSeenIds.Add(id);
			if (fresh)
			{
				inboxSeenOrder.Add(id);
				while (inboxSeenOrder.Count > InboxSeenLimit)
				{
					string oldest = inboxSeenOrder[0];
					inboxSeenOrder.RemoveAt(0);
					inboxSeenIds.Remove(oldest);
				}
				inboxStateDirty = true;
			}
		}
		if (!fresh)
		{
			return;
		}
		try
		{
			await InboxProcessMessageCoreAsync(view, message, id);
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxNoteError(ex.Message);
		}
	}

	private async Task InboxProcessMessageCoreAsync(WebView2 view, UnReadMessagesModel message, string id)
	{
		DateTime started = DateTime.UtcNow;
		if (message.isPoll)
		{
			return;
		}
		string chatId = (message.chatId ?? "").Trim();
		if (chatId.Length == 0 || chatId.EndsWith("@broadcast", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		InboxSettingsModel settings = InboxSettingsSnapshot();
		bool isGroup = chatId.IndexOf("@g.us", StringComparison.OrdinalIgnoreCase) >= 0;
		if (isGroup && !settings.ReplyToGroups)
		{
			return;
		}
		string number = isGroup ? chatId : await InboxResolveNumberAsync(view, chatId);
		if (!isGroup)
		{
			if (string.IsNullOrWhiteSpace(number))
			{
				return;
			}
			await InboxEnsureOwnNumberAsync(view);
			if (InboxIsOwnNumber(number))
			{
				return;
			}
		}
		string body = message.body ?? "";
		if (!isGroup && settings.AutoSave)
		{
			string name = InboxSavedName(number);
			if (name.Length == 0)
			{
				name = await InboxLookupNameAsync(view, number, chatId);
			}
			InboxRecordNumber(number, name, "in");
		}
		// 1.0.28: a one-to-one reply that asks to stop (STOP, UNSUBSCRIBE, إلغاء, إيقاف, توقف, لا ترسل) puts the sender on the
		// opt-out list, whether or not auto reply is on, and gets no automatic reply. Campaigns skip them from now on.
		if (!isGroup)
		{
			string stopKeyword = ComplianceStopKeyword(body);
			if (stopKeyword != null)
			{
				ComplianceRecordReplyOptOut(number, chatId, stopKeyword);
				return;
			}
		}
		if (string.IsNullOrWhiteSpace(body))
		{
			if (!settings.Enabled)
			{
				return;
			}
			body = await InboxTranscribeAsync(view, id);
			if (string.IsNullOrWhiteSpace(body))
			{
				return;
			}
		}
		string key = isGroup ? chatId : number;
		string context = InboxHistoryContext(key);
		InboxAppendHistory(key, body);
		if (!settings.Enabled || !InboxCanReply(settings, key))
		{
			return;
		}
		// 1.0.27: a chat WhatsApp shows only by its linked id has no phone number for the block list / safety history.
		bool phoneKnown = !isGroup && !YajesPlus.Contacts.WaJid.IsLid(number);
		if (isGroup ? SendGuardIsPaused() : phoneKnown ? SendGuardIsBlocked(number) : SendGuardIsPaused())
		{
			return;
		}
		RuleTransactionModel rule = null;
		try
		{
			rule = AutoReplyMatchRule(AutoReplyRulesSnapshot(), body);
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
		if (rule != null)
		{
			string ruleText = AutoReplyRuleMessage(rule);
			if (!string.IsNullOrWhiteSpace(ruleText))
			{
				if (await InboxSendTextAsync(view, chatId, isGroup, number, ruleText, false, settings.AutoSave))
				{
					InboxRecordRecent(key, number, isGroup, body, ruleText, "rule", rule.IsFallBack ? "" : rule.userInput, started);
				}
				return;
			}
			if (AutoReplyRuleHasAttachments(rule))
			{
				return;
			}
		}
		if (!settings.AiEnabled)
		{
			return;
		}
		string reply;
		try
		{
			reply = await AiReplyGenerateAsync(body, context);
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxNoteError(ex.Message);
			return;
		}
		reply = (reply ?? "").Trim();
		if (reply.Length == 0)
		{
			return;
		}
		if (settings.VoiceReply)
		{
			string audio = "";
			try
			{
				audio = await AiReplySpeakAsync(reply);
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
			}
			audio = InboxStripBase64(audio);
			if (audio.Length > 0)
			{
				bool sent = false;
				try
				{
					sent = await Task.Run(() => WPPHelper.sendAudioFileSync(view, chatId, audio));
				}
				catch (Exception ex)
				{
					InboxLogError(ex);
				}
				if (sent)
				{
					InboxNoteReply(key, true);
					InboxRecordRecent(key, number, isGroup, body, reply, "voice", "", started);
					if (!isGroup && !YajesPlus.Contacts.WaJid.IsLid(number))
					{
						SendGuardRecord(number, InboxSavedName(number));
					}
					if (!isGroup && settings.AutoSave)
					{
						InboxRecordOutgoing(number, "");
					}
					return;
				}
			}
		}
		if (await InboxSendTextAsync(view, chatId, isGroup, number, reply, true, settings.AutoSave))
		{
			InboxRecordRecent(key, number, isGroup, body, reply, "ai", "", started);
		}
	}

	private async Task<bool> InboxSendTextAsync(WebView2 view, string chatId, bool isGroup, string number, string text, bool ai, bool autoSave)
	{
		try
		{
			bool sent = await Task.Run(async () => await WPPHelper.SendMessageSync(view, chatId, EscapeJsTemplate(text), false, false, null));
			if (!sent)
			{
				InboxNoteError(InboxText("WhatsApp did not confirm the reply was sent.", "لم يؤكد واتساب إرسال الرد."));
				return false;
			}
			InboxNoteReply(isGroup ? chatId : number, ai);
			if (!isGroup)
			{
				if (!YajesPlus.Contacts.WaJid.IsLid(number))
				{
					SendGuardRecord(number, InboxSavedName(number));
				}
				if (autoSave)
				{
					InboxRecordOutgoing(number, "");
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxNoteError(ex.Message);
			return false;
		}
	}

	private void InboxNoteReply(string key, bool ai)
	{
		DateTime now = DateTime.UtcNow;
		lock (inboxLock)
		{
			InboxEnsureStateLoadedLocked();
			inboxState.Replies++;
			if (ai)
			{
				inboxState.AiReplies++;
			}
			inboxState.LastReply = InboxStamp(now);
			InboxCountTodayLocked();
			inboxState.LastReplies[key] = InboxStamp(now);
			inboxStateDirty = true;
			inboxReplyWindow.Add(now);
		}
		InboxPersistState(true);
	}

	private bool InboxCanReply(InboxSettingsModel settings, string key)
	{
		if (InboxQuietNow(settings))
		{
			return false;
		}
		DateTime now = DateTime.UtcNow;
		lock (inboxLock)
		{
			inboxReplyWindow.RemoveAll(stamp => now - stamp >= TimeSpan.FromHours(1) || now - stamp < TimeSpan.FromHours(-1));
			if (settings.MaxPerHour > 0 && inboxReplyWindow.Count >= settings.MaxPerHour)
			{
				return false;
			}
			if (settings.CooldownDays > 0 && inboxState != null && inboxState.LastReplies.TryGetValue(key, out string lastText) && InboxTryParseStamp(lastText, out DateTime last))
			{
				if (now - last < TimeSpan.FromDays(settings.CooldownDays))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool InboxQuietNow(InboxSettingsModel settings)
	{
		string fromText = settings.QuietFrom ?? "";
		string toText = settings.QuietTo ?? "";
		if (fromText.Length == 0 || toText.Length == 0)
		{
			return false;
		}
		if (!DateTime.TryParseExact(fromText, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime from)
			|| !DateTime.TryParseExact(toText, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime to))
		{
			return false;
		}
		TimeSpan start = from.TimeOfDay;
		TimeSpan end = to.TimeOfDay;
		if (start == end)
		{
			return false;
		}
		TimeSpan now = DateTime.Now.TimeOfDay;
		if (start < end)
		{
			return now >= start && now < end;
		}
		return now >= start || now < end;
	}

	/// <summary>The phone number ("+9665...") of a one-to-one chat. 1.0.27: a chat WhatsApp keeps under a linked id
	/// ("1363...@lid") is resolved through WhatsApp's own lid -> phone mapping (wa-bridge v4, then the vendor helper);
	/// when WhatsApp does not say, the answer is the lid key "lid:1363..." (an id, shown as "unknown number"), never the
	/// lid's digits as a phone number (1.0.26 and older saved "+136322379415602").</summary>
	private async Task<string> InboxResolveNumberAsync(WebView2 view, string chatId)
	{
		string value = (chatId ?? "").Trim();
		YajesPlus.Contacts.WaJidKind kind = YajesPlus.Contacts.WaJid.Kind(value);
		if (kind == YajesPlus.Contacts.WaJidKind.Phone)
		{
			return YajesPlus.Contacts.WaJid.Phone(value);
		}
		if (kind != YajesPlus.Contacts.WaJidKind.Lid)
		{
			return "";
		}
		string lidKey = YajesPlus.Contacts.WaJid.LidKey(value);
		lock (inboxLock)
		{
			if (inboxLidCache.TryGetValue(lidKey, out string cached))
			{
				return cached;
			}
		}
		string phone = await WaJs.LidToPhoneAsync(view, lidKey);
		if (phone.Length == 0)
		{
			try
			{
				string replacement = await WPPHelper.ResolveLidToNumber(view, YajesPlus.Contacts.WaJid.LidJid(lidKey));
				// The vendor helper answers the lid itself (or its digits) when it cannot map it: only a real phone id counts.
				if (YajesPlus.Contacts.WaJid.Kind(replacement) == YajesPlus.Contacts.WaJidKind.Phone && (replacement ?? "").IndexOf('@') > 0)
				{
					phone = YajesPlus.Contacts.WaJid.Phone(replacement);
				}
			}
			catch (Exception ex)
			{
				InboxLogError(ex);
			}
		}
		if (phone.Length > 0)
		{
			lock (inboxLock)
			{
				if (inboxLidCache.Count > 2000)
				{
					inboxLidCache.Clear();
				}
				inboxLidCache[lidKey] = phone;
			}
			// A row saved earlier under the lid becomes this number (counts and label kept).
			InboxMergeLidIntoPhone(lidKey, phone);
			return phone;
		}
		return lidKey;
	}

	private async Task InboxEnsureOwnNumberAsync(WebView2 view)
	{
		if (!string.IsNullOrEmpty(inboxOwnNumber) && (DateTime.UtcNow - inboxOwnNumberStamp).TotalMinutes < 30)
		{
			return;
		}
		inboxOwnNumberStamp = DateTime.UtcNow;
		try
		{
			string own = await WPPHelper.getMyUserId(view);
			string normalized = InboxNormalizeNumber(own);
			if (normalized.Length > 0)
			{
				inboxOwnNumber = normalized;
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
	}

	private bool InboxIsOwnNumber(string number)
	{
		return !string.IsNullOrEmpty(inboxOwnNumber) && string.Equals(inboxOwnNumber, number, StringComparison.Ordinal);
	}

	/// <summary>1.0.27: the one name for a chat (saved name, then verified business name, then profile name), asked by
	/// the chat's own id so a linked id works too. Never WhatsApp's formatted name, which is the phone number for an
	/// unsaved contact (1.0.26 put "+966 55 326 5524" in the label of a lid row that way).</summary>
	private async Task<string> InboxLookupNameAsync(WebView2 view, string number, string chatId = "")
	{
		string cacheKey = number ?? "";
		lock (inboxLock)
		{
			if (inboxNameCache.TryGetValue(cacheKey, out string cached))
			{
				return cached;
			}
		}
		if (inboxNameLookupBudget <= 0)
		{
			return "";
		}
		inboxNameLookupBudget--;
		string name = "";
		try
		{
			string jid = YajesPlus.Contacts.WaJid.Kind(chatId) != YajesPlus.Contacts.WaJidKind.Empty ? chatId
				: YajesPlus.Contacts.WaJid.IsLid(number) ? YajesPlus.Contacts.WaJid.LidJid(number) : (number ?? "").TrimStart('+') + "@c.us";
			Task<string> task = WaJs.BestNameAsync(view, jid);
			Task finished = await Task.WhenAny(task, Task.Delay(2500));
			if (finished == task && task.Status == TaskStatus.RanToCompletion)
			{
				name = task.Result ?? "";
			}
			if (name.Length == 0 && !YajesPlus.Contacts.WaJid.IsLid(number))
			{
				Task<string> vendor = WPPHelper.GetContactNameAsync(view, (number ?? "").TrimStart('+'));
				finished = await Task.WhenAny(vendor, Task.Delay(2500));
				if (finished == vendor && vendor.Status == TaskStatus.RanToCompletion)
				{
					name = YajesPlus.Contacts.WaJid.CleanName(vendor.Result);
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
		name = YajesPlus.Contacts.WaJid.CleanName(name);
		if (name.Length > 120)
		{
			name = name.Substring(0, 120);
		}
		lock (inboxLock)
		{
			if (inboxNameCache.Count > 5000)
			{
				inboxNameCache.Clear();
			}
			inboxNameCache[cacheKey] = name;
		}
		return name;
	}

	private string InboxHistoryContext(string key)
	{
		lock (inboxLock)
		{
			if (!inboxChatHistory.TryGetValue(key, out List<string> history) || history.Count == 0)
			{
				return "";
			}
			int start = Math.Max(0, history.Count - 4);
			return string.Join("\n", history.Skip(start));
		}
	}

	private void InboxAppendHistory(string key, string body)
	{
		lock (inboxLock)
		{
			if (!inboxChatHistory.TryGetValue(key, out List<string> history))
			{
				history = new List<string>();
				inboxChatHistory[key] = history;
			}
			history.Add(body.Length > 2000 ? body.Substring(0, 2000) : body);
			while (history.Count > InboxHistoryLimit)
			{
				history.RemoveAt(0);
			}
			if (inboxChatHistory.Count > 2000)
			{
				inboxChatHistory.Clear();
				history = new List<string> { body };
				inboxChatHistory[key] = history;
			}
		}
	}

	private async Task<string> InboxTranscribeAsync(WebView2 view, string id)
	{
		lock (inboxLock)
		{
			if (inboxVoiceFailures.Contains(id))
			{
				return "";
			}
		}
		try
		{
			string base64 = await InboxDownloadMediaAsync(view, id);
			base64 = InboxStripBase64(base64);
			if (base64.Length == 0)
			{
				InboxVoiceFail(id);
				return "";
			}
			string transcript = await AiReplyTranscribeAsync(base64, "voice-" + InboxSafeFilePart(id) + ".ogg");
			transcript = (transcript ?? "").Trim();
			if (transcript.Length == 0)
			{
				InboxVoiceFail(id);
				return "";
			}
			return transcript;
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
			InboxVoiceFail(id);
			return "";
		}
	}

	private async Task<string> InboxDownloadMediaAsync(WebView2 view, string id)
	{
		string idJson = JsonConvert.SerializeObject(id);
		string script = "(async()=>{try{const id=" + idJson + ";"
			+ "const call=async(fn)=>{try{const r=await fn(id);return r&&r.base64?String(r.base64):'';}catch(e){return '';}};"
#if STORE_EDITION
			+ ""
#else
			+ "if(window.WPP&&window.WPP.chat&&typeof window.WPP.chat.downloadMedia==='function'){const a=await call(window.WPP.chat.downloadMedia.bind(window.WPP.chat));if(a)return a;}"
#endif
#if STORE_EDITION
			+ ""
#else
			+ "if(typeof WPP!=='undefined'&&WPP.chat&&typeof WPP.chat.downloadMedia==='function'){const b=await call(WPP.chat.downloadMedia.bind(WPP.chat));if(b)return b;}"
#endif
			+ "return '';}catch(e){return '';}})()";
		Task<string> task = view.ExecuteScriptAsync(script);
		Task finished = await Task.WhenAny(task, Task.Delay(20000));
		if (finished != task)
		{
			_ = task.ContinueWith(item => { _ = item.Exception; }, TaskScheduler.Default);
			return "";
		}
		string raw = await task;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "";
		}
		string value = raw;
		try
		{
			value = JsonConvert.DeserializeObject<string>(raw) ?? raw;
		}
		catch (Exception)
		{
		}
		if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
		{
			return "";
		}
		return value;
	}

	private void InboxVoiceFail(string id)
	{
		bool first;
		lock (inboxLock)
		{
			if (inboxVoiceFailures.Count > 2000)
			{
				inboxVoiceFailures.Clear();
			}
			first = inboxVoiceFailures.Add(id);
		}
		if (first)
		{
			InboxLogError(new InvalidOperationException("Voice transcription skipped for message " + id));
		}
	}

	private WebCommandResult ExecuteInboxCommand(string type, JObject payload)
	{
		InboxEnsureStarted();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "inbox.state":
			return new WebCommandResult { Data = InboxSnapshot() };
		case "inbox.save":
			return InboxSaveSettings(payload ?? new JObject());
		case "inbox.start":
			InboxUpdateEnabled(true);
			_ = InboxPollAsync(false);
			return new WebCommandResult { Data = InboxSnapshot() };
		case "inbox.stop":
			InboxUpdateEnabled(false);
			return new WebCommandResult { Data = InboxSnapshot() };
		case "inbox.poll-now":
			return new WebCommandResult
			{
				Async = async delegate
				{
					await InboxPollAsync(true);
					return (object)InboxSnapshot();
				}
			};
		case "inbox.record-outgoing":
			InboxRecordOutgoing(payload?.Value<string>("number") ?? "", payload?.Value<string>("name") ?? "");
			return new WebCommandResult { Data = InboxSnapshot() };
		case "inbox.saved":
			return InboxSavedCommand(payload ?? new JObject());
		case "inbox.send-manual":
			return InboxSendManualCommand(payload ?? new JObject());
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult InboxSaveSettings(JObject payload)
	{
		lock (inboxLock)
		{
			InboxSettingsModel model = InboxEnsureSettingsLocked();
			if (payload["enabled"] != null)
			{
				model.Enabled = payload.Value<bool?>("enabled") ?? model.Enabled;
			}
			if (payload["aiEnabled"] != null)
			{
				model.AiEnabled = payload.Value<bool?>("aiEnabled") ?? model.AiEnabled;
			}
			if (payload["autoSave"] != null)
			{
				model.AutoSave = payload.Value<bool?>("autoSave") ?? model.AutoSave;
			}
			if (payload["replyToGroups"] != null)
			{
				model.ReplyToGroups = payload.Value<bool?>("replyToGroups") ?? model.ReplyToGroups;
			}
			if (payload["voiceReply"] != null)
			{
				model.VoiceReply = payload.Value<bool?>("voiceReply") ?? model.VoiceReply;
			}
			if (payload["cooldownDays"] != null)
			{
				model.CooldownDays = Math.Max(0, Math.Min(365, payload.Value<int?>("cooldownDays") ?? model.CooldownDays));
			}
			if (payload["maxPerHour"] != null)
			{
				model.MaxPerHour = Math.Max(0, Math.Min(600, payload.Value<int?>("maxPerHour") ?? model.MaxPerHour));
			}
			if (payload["quietFrom"] != null)
			{
				model.QuietFrom = InboxCleanTime(payload.Value<string>("quietFrom"));
			}
			if (payload["quietTo"] != null)
			{
				model.QuietTo = InboxCleanTime(payload.Value<string>("quietTo"));
			}
			InboxSaveSettingsFileLocked();
		}
		return new WebCommandResult { Data = InboxSnapshot() };
	}

	private object InboxSnapshot()
	{
		InboxEnsureStateLoaded();
		InboxSettingsModel settings = InboxSettingsSnapshot();
		long replies = 0;
		long aiReplies = 0;
		long polls = 0;
		long errors = 0;
		string lastPoll = "";
		string lastReply = "";
		string lastError = inboxLastError;
		lock (inboxLock)
		{
			if (inboxState != null)
			{
				replies = inboxState.Replies;
				aiReplies = inboxState.AiReplies;
				polls = inboxState.Polls;
				errors = inboxState.Errors;
				lastPoll = inboxState.LastPoll ?? "";
				lastReply = inboxState.LastReply ?? "";
				if (string.IsNullOrWhiteSpace(lastError))
				{
					lastError = inboxState.LastError ?? "";
				}
			}
		}
		int savedIn;
		int savedOut;
		int saved = InboxNumbersStats(out savedIn, out savedOut);
		System.Windows.Forms.Timer timer = inboxTimer;
		bool engine = false;
		if (timer != null)
		{
			try
			{
				engine = timer.Enabled;
			}
			catch (ObjectDisposedException)
			{
				engine = false;
			}
		}
		return new
		{
			running = settings.Enabled,
			engine,
			connected = webConnection == "connected",
			busy = Volatile.Read(ref inboxPolling) != 0,
			lastPoll,
			lastReply,
			lastError,
			replies,
			repliesToday = InboxRepliesToday(),
			recent = InboxRecentSnapshot(),
			aiReplies,
			polls,
			errors,
			saved,
			savedIn,
			savedOut,
			settings = new
			{
				enabled = settings.Enabled,
				aiEnabled = settings.AiEnabled,
				cooldownDays = settings.CooldownDays,
				autoSave = settings.AutoSave,
				quietFrom = settings.QuietFrom,
				quietTo = settings.QuietTo,
				maxPerHour = settings.MaxPerHour,
				replyToGroups = settings.ReplyToGroups,
				voiceReply = settings.VoiceReply
			},
			paths = new
			{
				settings = InboxSettingsPath(),
				state = InboxStatePath(),
				numbers = InboxNumbersPath()
			}
		};
	}
}
