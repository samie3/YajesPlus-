using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace YajesPlus.Google;

public sealed class GoogleTokens
{
	[JsonProperty("refresh")]
	public string RefreshToken { get; set; } = "";

	[JsonProperty("access")]
	public string AccessToken { get; set; } = "";

	[JsonProperty("expires")]
	public DateTime ExpiresAtUtc { get; set; }

	[JsonProperty("scope")]
	public string Scope { get; set; } = "";

	[JsonProperty("email")]
	public string Email { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("connected")]
	public DateTime ConnectedAtUtc { get; set; }

	[JsonProperty("reconnect")]
	public bool NeedsReconnect { get; set; }

	public bool AccessValid(DateTime nowUtc)
	{
		return !string.IsNullOrEmpty(AccessToken) && ExpiresAtUtc > nowUtc.AddSeconds(60);
	}

	public bool HasScope(string scope)
	{
		return (Scope ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Contains(scope, StringComparer.Ordinal);
	}

	/// <summary>True when the grant allows what <paramref name="scope"/> allows (full Contacts covers read-only Contacts).</summary>
	public bool Covers(string scope)
	{
		if (string.IsNullOrEmpty(scope) || HasScope(scope))
		{
			return true;
		}
		return scope == GoogleConfig.ScopeContactsRead && HasScope(GoogleConfig.ScopeContacts);
	}
}

/// <summary>Keeps the Google tokens in one file encrypted for the current Windows user (DPAPI on Windows).
/// The protector is injected so the logic is testable off Windows.</summary>
public sealed class GoogleTokenStore
{
	private static readonly byte[] Magic = Encoding.ASCII.GetBytes("YPG1");

	private readonly string path;

	private readonly Func<byte[], byte[]> protect;

	private readonly Func<byte[], byte[]> unprotect;

	private readonly object gate = new object();

	public GoogleTokenStore(string path, Func<byte[], byte[]> protect, Func<byte[], byte[]> unprotect)
	{
		this.path = path ?? throw new ArgumentNullException(nameof(path));
		this.protect = protect ?? throw new ArgumentNullException(nameof(protect));
		this.unprotect = unprotect ?? throw new ArgumentNullException(nameof(unprotect));
	}

	public string FilePath => path;

	public GoogleTokens Load()
	{
		lock (gate)
		{
			try
			{
				if (!File.Exists(path))
				{
					return null;
				}
				byte[] raw = File.ReadAllBytes(path);
				if (raw.Length <= Magic.Length || !raw.Take(Magic.Length).SequenceEqual(Magic))
				{
					return null;
				}
				byte[] clear = unprotect(raw.Skip(Magic.Length).ToArray());
				GoogleTokens tokens = JsonConvert.DeserializeObject<GoogleTokens>(Encoding.UTF8.GetString(clear));
				return tokens != null && !string.IsNullOrEmpty(tokens.RefreshToken) ? tokens : null;
			}
			catch (Exception)
			{
				// Unreadable (other Windows user, corrupted): treat as not connected.
				return null;
			}
		}
	}

	public void Save(GoogleTokens tokens)
	{
		if (tokens == null || string.IsNullOrEmpty(tokens.RefreshToken))
		{
			throw new ArgumentException("A refresh token is required.", nameof(tokens));
		}
		lock (gate)
		{
			string folder = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(folder))
			{
				Directory.CreateDirectory(folder);
			}
			byte[] sealedData = protect(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(tokens)));
			byte[] output = Magic.Concat(sealedData).ToArray();
			string temp = path + ".tmp";
			File.WriteAllBytes(temp, output);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			File.Move(temp, path);
		}
	}

	public void Clear()
	{
		lock (gate)
		{
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch (Exception)
			{
			}
		}
	}
}
