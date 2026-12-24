using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus.StoreApp;

/// <summary>Store edition settings (SysFiles\store-edition.json). The access token is kept only DPAPI-encrypted.</summary>
public sealed class StoreSettings
{
	/// <summary>"assisted" (click-to-chat, the user presses Send) or "cloud" (WhatsApp Business Cloud API).</summary>
	public string Mode { get; set; } = "assisted";

	/// <summary>Assisted send opens chats in the WhatsApp app ("app") or in the browser through wa.me ("web").</summary>
	public string OpenIn { get; set; } = "app";

	public bool AddOptOutLine { get; set; } = true;

	/// <summary>Own opt-out line; empty = the default line in the message's language.</summary>
	public string OptOutLine { get; set; } = "";

	public string CloudPhoneNumberId { get; set; } = "";

	public string CloudBusinessAccountId { get; set; } = "";

	public string CloudApiVersion { get; set; } = StoreLogic.DefaultApiVersion;

	/// <summary>Base64 of the DPAPI (CurrentUser) protected token.</summary>
	public string CloudTokenProtected { get; set; } = "";

	public string CloudVerifiedName { get; set; } = "";

	public string CloudDisplayNumber { get; set; } = "";

	public string CloudCheckedAt { get; set; } = "";

	public string UsageDay { get; set; } = "";

	public int UsageCount { get; set; }
}

/// <summary>What is recorded about one person's consent (keyed by international digits).</summary>
public sealed class ConsentEntry
{
	public bool OptIn { get; set; }

	/// <summary>Where the agreement came from, in the sender's words ("booking form", "in the shop", "confirmed before sending").</summary>
	public string Source { get; set; } = "";

	/// <summary>UTC, ISO 8601.</summary>
	public string At { get; set; } = "";

	public bool OptOut { get; set; }

	public string OptOutAt { get; set; } = "";
}

public sealed class SessionItem
{
	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";

	public string City { get; set; } = "";

	/// <summary>pending, opened, sent, skipped, failed, optout</summary>
	public string Status { get; set; } = "pending";

	public string Detail { get; set; } = "";

	public string MessageId { get; set; } = "";

	public string At { get; set; } = "";

	/// <summary>Counted against the free daily allowance already (counted once).</summary>
	public bool Counted { get; set; }
}

/// <summary>One send: assisted (one chat at a time) or through the Cloud API (in the background).</summary>
public sealed class StoreSession
{
	public string Id { get; set; } = "";

	public string Mode { get; set; } = "assisted";

	public string Title { get; set; } = "";

	public string Created { get; set; } = "";

	public string Finished { get; set; } = "";

	/// <summary>running, paused, finished, stopped, limit</summary>
	public string Status { get; set; } = "running";

	public string Message { get; set; } = "";

	public bool AddOptOutLine { get; set; } = true;

	public string OptOutLine { get; set; } = "";

	/// <summary>Cloud API: "text" or "template".</summary>
	public string CloudKind { get; set; } = "text";

	public string TemplateName { get; set; } = "";

	public string TemplateLanguage { get; set; } = "ar";

	public string TemplateParameters { get; set; } = "";

	public string Problem { get; set; } = "";

	public int Index { get; set; }

	public List<SessionItem> Items { get; set; } = new List<SessionItem>();
}

/// <summary>A saved send to start later (the app reminds; a Cloud API send can start by itself).</summary>
public sealed class StoreReminder
{
	public string Id { get; set; } = "";

	public string Title { get; set; } = "";

	/// <summary>UTC, ISO 8601.</summary>
	public string At { get; set; } = "";

	/// <summary>Cloud API sends only: start at the time without asking.</summary>
	public bool AutoStart { get; set; }

	/// <summary>waiting, due, done, dismissed</summary>
	public string Status { get; set; } = "waiting";

	/// <summary>The same payload store.session.start takes.</summary>
	public JObject Draft { get; set; } = new JObject();
}

public sealed class StoreFile
{
	public int Version { get; set; } = 1;

	public StoreSettings Settings { get; set; } = new StoreSettings();

	public StoreSession Session { get; set; }

	public List<StoreSession> History { get; set; } = new List<StoreSession>();

	public List<StoreReminder> Reminders { get; set; } = new List<StoreReminder>();
}

/// <summary>Reads and writes the Store edition files in SysFiles (atomic writes; a damaged file is kept aside).</summary>
public sealed class StoreData
{
	private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("YajesPlus.StoreEdition.CloudToken.v1");

	private readonly string folder;

	private readonly object gate = new object();

	private StoreFile file;

	private Dictionary<string, ConsentEntry> consent;

	public StoreData(string sysFolder)
	{
		folder = sysFolder;
	}

	public string MainPath => Path.Combine(folder, "store-edition.json");

	public string ConsentPath => Path.Combine(folder, "store-consent.json");

	public object Gate => gate;

	public StoreFile File
	{
		get
		{
			lock (gate)
			{
				if (file == null)
				{
					file = Read<StoreFile>(MainPath) ?? new StoreFile();
					file.Settings = file.Settings ?? new StoreSettings();
					file.History = file.History ?? new List<StoreSession>();
					file.Reminders = file.Reminders ?? new List<StoreReminder>();
				}
				return file;
			}
		}
	}

	public Dictionary<string, ConsentEntry> Consent
	{
		get
		{
			lock (gate)
			{
				if (consent == null)
				{
					Dictionary<string, ConsentEntry> read = Read<Dictionary<string, ConsentEntry>>(ConsentPath);
					consent = read != null ? new Dictionary<string, ConsentEntry>(read, StringComparer.Ordinal) : new Dictionary<string, ConsentEntry>(StringComparer.Ordinal);
				}
				return consent;
			}
		}
	}

	public void Save()
	{
		lock (gate)
		{
			StoreFile current = File;
			if (current.History.Count > 30)
			{
				current.History = current.History.Skip(current.History.Count - 30).ToList();
			}
			Write(MainPath, current);
		}
	}

	public void SaveConsent()
	{
		lock (gate)
		{
			Write(ConsentPath, Consent);
		}
	}

	private static T Read<T>(string path) where T : class
	{
		try
		{
			if (!System.IO.File.Exists(path))
			{
				return null;
			}
			return JsonConvert.DeserializeObject<T>(System.IO.File.ReadAllText(path, Encoding.UTF8));
		}
		catch (Exception ex)
		{
			Utils.LogError("StoreData.Read", ex);
			try
			{
				System.IO.File.Copy(path, path + ".damaged-" + DateTime.Now.ToString("yyyyMMddHHmmss"), overwrite: true);
			}
			catch (Exception)
			{
			}
			return null;
		}
	}

	private static void Write(string path, object value)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		string temp = path + ".tmp";
		System.IO.File.WriteAllText(temp, JsonConvert.SerializeObject(value, Formatting.Indented), new UTF8Encoding(false));
		if (System.IO.File.Exists(path))
		{
			System.IO.File.Replace(temp, path, null);
		}
		else
		{
			System.IO.File.Move(temp, path);
		}
	}

	// ----- the Cloud API access token (DPAPI, this Windows user only) --------------------------------------------------

	public static string Protect(string token)
	{
		if (string.IsNullOrEmpty(token))
		{
			return "";
		}
		byte[] data = ProtectedData.Protect(Encoding.UTF8.GetBytes(token), Entropy, DataProtectionScope.CurrentUser);
		return Convert.ToBase64String(data);
	}

	public static string Unprotect(string stored)
	{
		if (string.IsNullOrEmpty(stored))
		{
			return "";
		}
		try
		{
			return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored), Entropy, DataProtectionScope.CurrentUser));
		}
		catch (Exception)
		{
			return "";
		}
	}

	// ----- consent book ------------------------------------------------------------------------------------------

	public ConsentEntry ConsentOf(string phone)
	{
		lock (gate)
		{
			return Consent.TryGetValue(phone ?? "", out ConsentEntry entry) ? entry : null;
		}
	}

	public void SetOptIn(IEnumerable<string> phones, bool optIn, string source)
	{
		string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
		lock (gate)
		{
			foreach (string phone in phones ?? Enumerable.Empty<string>())
			{
				if (string.IsNullOrEmpty(phone))
				{
					continue;
				}
				if (!Consent.TryGetValue(phone, out ConsentEntry entry))
				{
					entry = new ConsentEntry();
					Consent[phone] = entry;
				}
				entry.OptIn = optIn;
				entry.Source = optIn ? (string.IsNullOrWhiteSpace(source) ? entry.Source : source.Trim()) : "";
				entry.At = optIn ? now : "";
			}
		}
	}

	public void SetOptOut(IEnumerable<string> phones, bool optOut)
	{
		string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
		lock (gate)
		{
			foreach (string phone in phones ?? Enumerable.Empty<string>())
			{
				if (string.IsNullOrEmpty(phone))
				{
					continue;
				}
				if (!Consent.TryGetValue(phone, out ConsentEntry entry))
				{
					entry = new ConsentEntry();
					Consent[phone] = entry;
				}
				entry.OptOut = optOut;
				entry.OptOutAt = optOut ? now : "";
			}
		}
	}

	// ----- free daily allowance ----------------------------------------------------------------------------------

	public int UsedToday()
	{
		StoreSettings settings = File.Settings;
		return StoreLogic.UsedToday(settings.UsageDay, settings.UsageCount, StoreLogic.DayKey(DateTime.Now));
	}

	/// <summary>Counts one message; false (nothing counted) when the free allowance for today is used up.</summary>
	public bool TryUse(bool unlocked)
	{
		lock (gate)
		{
			StoreSettings settings = File.Settings;
			string today = StoreLogic.DayKey(DateTime.Now);
			int used = StoreLogic.UsedToday(settings.UsageDay, settings.UsageCount, today);
			if (StoreLogic.Remaining(unlocked, used) <= 0)
			{
				return false;
			}
			settings.UsageDay = today;
			settings.UsageCount = used + 1;
			return true;
		}
	}
}

/// <summary>The official WhatsApp Business Cloud API (graph.facebook.com) with the user's own phone number id and token.</summary>
public static class CloudApiClient
{
	private static readonly HttpClient Http = CreateClient();

	private static HttpClient CreateClient()
	{
		try
		{
			System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
		}
		catch (Exception)
		{
		}
		HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
		client.DefaultRequestHeaders.UserAgent.ParseAdd("YajesPlus-Store/1.0");
		return client;
	}

	public sealed class Answer
	{
		public int Status { get; set; }

		public string Body { get; set; } = "";
	}

	private static async Task<Answer> CallAsync(HttpMethod method, string url, string token, JObject body, CancellationToken cancel)
	{
		using (HttpRequestMessage request = new HttpRequestMessage(method, url))
		{
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? "");
			if (body != null)
			{
				request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
			}
			try
			{
				using (HttpResponseMessage response = await Http.SendAsync(request, cancel).ConfigureAwait(false))
				{
					string text = response.Content != null ? await response.Content.ReadAsStringAsync().ConfigureAwait(false) : "";
					return new Answer { Status = (int)response.StatusCode, Body = text ?? "" };
				}
			}
			catch (OperationCanceledException) when (cancel.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex)
			{
				// No connection, DNS, TLS or a timeout: status 0 (StoreLogic says "no internet connection").
				Utils.LogError("CloudApi", ex);
				return new Answer { Status = 0, Body = "" };
			}
		}
	}

	/// <summary>GET /{phone-number-id}: checks the id and token, answers the number and its verified business name.</summary>
	public static Task<Answer> CheckNumberAsync(string version, string phoneNumberId, string token, CancellationToken cancel)
	{
		return CallAsync(HttpMethod.Get, StoreLogic.GraphBase(version) + Uri.EscapeDataString(phoneNumberId) + "?fields=display_phone_number,verified_name,quality_rating", token, null, cancel);
	}

	/// <summary>GET /{waba-id}/message_templates: the account's templates with their status.</summary>
	public static Task<Answer> TemplatesAsync(string version, string businessAccountId, string token, CancellationToken cancel)
	{
		return CallAsync(HttpMethod.Get, StoreLogic.GraphBase(version) + Uri.EscapeDataString(businessAccountId) + "/message_templates?fields=name,language,status,category,components&limit=200", token, null, cancel);
	}

	/// <summary>POST /{phone-number-id}/messages.</summary>
	public static Task<Answer> SendAsync(string version, string phoneNumberId, string token, JObject payload, CancellationToken cancel)
	{
		return CallAsync(HttpMethod.Post, StoreLogic.GraphBase(version) + Uri.EscapeDataString(phoneNumberId) + "/messages", token, payload, cancel);
	}
}
