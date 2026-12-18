using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using YajesPlus.GoogleMaps;

// Yajes Plus 1.1.0 (feat/maps): optional enrichment of Google Maps leads from the business's own website (social
// profiles, emails) and an email check by syntax and DNS MX record. No SMTP probing and no paid service: one or two
// page requests per website and a DNS query per email domain, cached for a week.
namespace YajesPlus.MapsPlus;

internal static class MapsEmailCheck
{
	private static readonly TimeSpan CacheAge = TimeSpan.FromDays(7);

	private const ushort DnsTypeMx = 15;
	private const uint DnsQueryStandard = 0;
	private const int ErrorSuccess = 0;
	private const int DnsErrorNameError = 9003;
	private const int DnsInfoNoRecords = 9501;

	[DllImport("dnsapi.dll", EntryPoint = "DnsQuery_W", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int DnsQuery(string name, ushort type, uint options, IntPtr extra, out IntPtr results, IntPtr reserved);

	[DllImport("dnsapi.dll", EntryPoint = "DnsRecordListFree")]
	private static extern void DnsRecordListFree(IntPtr records, int freeType);

	/// <summary>valid (has MX), no_mx (domain exists, no mail server), invalid (bad syntax or no such domain) or unknown.</summary>
	public static string Check(string email, MapsPlusStore store)
	{
		if (!MapsEmailSyntax.IsValid(email))
		{
			return MapsEmailStatus.Invalid;
		}
		string domain = MapsEmailSyntax.Domain(email);
		string cached = store == null ? null : store.CachedDomainStatus(domain, CacheAge);
		if (cached != null)
		{
			return cached;
		}
		string status = LookupMx(domain);
		if (store != null && status != MapsEmailStatus.Unknown)
		{
			store.CacheDomainStatus(domain, status);
		}
		return status;
	}

	private static string LookupMx(string domain)
	{
		try
		{
			IntPtr records;
			int code = DnsQuery(domain, DnsTypeMx, DnsQueryStandard, IntPtr.Zero, out records, IntPtr.Zero);
			try
			{
				if (code == DnsErrorNameError)
				{
					return MapsEmailStatus.Invalid;
				}
				if (code == DnsInfoNoRecords)
				{
					return MapsEmailStatus.NoMx;
				}
				if (code != ErrorSuccess)
				{
					return MapsEmailStatus.Unknown;
				}
				// DNS_RECORD: pNext, pName, then WORD wType. The answer can start with CNAME records.
				for (IntPtr record = records; record != IntPtr.Zero; record = Marshal.ReadIntPtr(record))
				{
					ushort type = (ushort)Marshal.ReadInt16(record, IntPtr.Size * 2);
					if (type == DnsTypeMx)
					{
						return MapsEmailStatus.Valid;
					}
				}
				return MapsEmailStatus.NoMx;
			}
			finally
			{
				if (records != IntPtr.Zero)
				{
					DnsRecordListFree(records, 1);
				}
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("email-check", domain + ": " + ex.Message);
			return MapsEmailStatus.Unknown;
		}
	}
}

internal static class MapsSiteFetcher
{
	private const int MaxBytes = 1536 * 1024;

	private static readonly Lazy<HttpClient> Client = new Lazy<HttpClient>(() =>
	{
		ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		HttpClientHandler handler = new HttpClientHandler
		{
			AllowAutoRedirect = true,
			MaxAutomaticRedirections = 5,
			AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
			UseCookies = false
		};
		HttpClient client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
		client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36");
		client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml");
		client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "ar,en;q=0.8");
		return client;
	});

	/// <summary>Reads the home page (and one contact page when the home page has no email). Null when unreachable.</summary>
	public static MapsSiteFindings Fetch(string website, CancellationToken cancel)
	{
		Uri start;
		string text = (website ?? "").Trim();
		if (text.Length == 0)
		{
			return null;
		}
		if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			text = "http://" + text;
		}
		if (!Uri.TryCreate(text, UriKind.Absolute, out start) || IsPrivateHost(start.Host))
		{
			return null;
		}
		string finalUrl;
		string html = Download(start, cancel, out finalUrl);
		if (html == null)
		{
			return null;
		}
		MapsSiteFindings findings = MapsSiteParser.Parse(html, finalUrl);
		if (findings.Emails.Count == 0 && findings.ContactPage.Length > 0 && !cancel.IsCancellationRequested)
		{
			Uri contact;
			string ignored;
			if (Uri.TryCreate(findings.ContactPage, UriKind.Absolute, out contact))
			{
				string contactHtml = Download(contact, cancel, out ignored);
				if (contactHtml != null)
				{
					MapsSiteFindings more = MapsSiteParser.Parse(contactHtml, contact.AbsoluteUri);
					foreach (string email in more.Emails.Where(email => !findings.Emails.Contains(email)))
					{
						findings.Emails.Add(email);
					}
					foreach (KeyValuePair<string, string> social in more.Socials.Where(social => !findings.Socials.ContainsKey(social.Key)))
					{
						findings.Socials[social.Key] = social.Value;
					}
				}
			}
		}
		return findings;
	}

	private static string Download(Uri uri, CancellationToken cancel, out string finalUrl)
	{
		finalUrl = uri.AbsoluteUri;
		try
		{
			using (HttpResponseMessage response = Client.Value.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancel).GetAwaiter().GetResult())
			{
				if (!response.IsSuccessStatusCode)
				{
					return null;
				}
				if (response.RequestMessage != null && response.RequestMessage.RequestUri != null)
				{
					finalUrl = response.RequestMessage.RequestUri.AbsoluteUri;
				}
				string mediaType = response.Content.Headers.ContentType == null ? "" : response.Content.Headers.ContentType.MediaType ?? "";
				if (mediaType.Length > 0 && mediaType.IndexOf("html", StringComparison.OrdinalIgnoreCase) < 0)
				{
					return null;
				}
				using (Stream stream = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
				using (MemoryStream buffer = new MemoryStream())
				{
					byte[] chunk = new byte[16384];
					int read;
					while (buffer.Length < MaxBytes && (read = stream.Read(chunk, 0, chunk.Length)) > 0)
					{
						buffer.Write(chunk, 0, read);
					}
					return Encoding.UTF8.GetString(buffer.ToArray());
				}
			}
		}
		catch (Exception ex)
		{
			if (!(ex is OperationCanceledException))
			{
				MapsLog.Write("enrich", uri.Host + ": " + ex.GetBaseException().Message);
			}
			return null;
		}
	}

	private static bool IsPrivateHost(string host)
	{
		string value = (host ?? "").ToLowerInvariant();
		if (value == "localhost" || value.EndsWith(".local", StringComparison.Ordinal))
		{
			return true;
		}
		IPAddress address;
		if (!IPAddress.TryParse(value, out address))
		{
			return false;
		}
		byte[] bytes = address.GetAddressBytes();
		return IPAddress.IsLoopback(address) || bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31 || bytes[0] == 169 && bytes[1] == 254);
	}
}

internal static class MapsEnricher
{
	private const int Parallelism = 4;

	/// <summary>Enriches the given places. progress(done, total). Returns how many places got new socials or emails.</summary>
	public static int Run(MapsPlusStore store, List<MapsPlusStore.EnrichCandidate> candidates, Func<bool> stopRequested, Action<int, int> progress)
	{
		int done = 0;
		int improved = 0;
		int total = candidates.Count;
		if (total == 0)
		{
			return 0;
		}
		using (CancellationTokenSource cancel = new CancellationTokenSource())
		{
			ParallelOptions options = new ParallelOptions { MaxDegreeOfParallelism = Parallelism, CancellationToken = cancel.Token };
			try
			{
				Parallel.ForEach(candidates, options, candidate =>
				{
					if (stopRequested != null && stopRequested())
					{
						cancel.Cancel();
						return;
					}
					try
					{
						MapsSiteFindings findings = null;
						bool siteChecked = false;
						if (!candidate.SiteChecked && candidate.Website.Length > 0)
						{
							findings = MapsSiteFetcher.Fetch(candidate.Website, cancel.Token);
							siteChecked = true;
						}
						List<string> emails = MapsMerge.JoinEmails(new[] { candidate.Emails }.Concat(findings == null ? Enumerable.Empty<string>() : findings.Emails))
							.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).ToList();
						Dictionary<string, string> checks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
						foreach (string email in emails.Take(10))
						{
							checks[email] = MapsEmailCheck.Check(email, store);
						}
						store.SaveEnrichment(candidate.Key, findings, siteChecked, checks);
						if (findings != null && (findings.Socials.Count > 0 || findings.Emails.Count > 0))
						{
							Interlocked.Increment(ref improved);
						}
					}
					catch (Exception ex)
					{
						MapsLog.Write("enrich", candidate.Key + ": " + ex.Message);
					}
					int current = Interlocked.Increment(ref done);
					if (progress != null)
					{
						progress(current, total);
					}
				});
			}
			catch (OperationCanceledException)
			{
			}
		}
		return improved;
	}
}
