using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Google;

/// <summary>Google sign-in (loopback + PKCE + state), token refresh and authorised JSON calls.
/// Plain HttpClient; no Google SDK.</summary>
public sealed class GoogleClient
{
	private static readonly HttpClient http = CreateHttp();

	private readonly GoogleTokenStore store;

	private readonly Func<bool> arabic;

	private readonly SemaphoreSlim refreshGate = new SemaphoreSlim(1, 1);

	private GoogleTokens tokens;

	private bool loaded;

	public GoogleClient(GoogleTokenStore store, Func<bool> arabic)
	{
		this.store = store ?? throw new ArgumentNullException(nameof(store));
		this.arabic = arabic ?? (() => false);
	}

	public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

	private bool Ar => arabic();

	private static HttpClient CreateHttp()
	{
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch (Exception)
		{
		}
		HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
		client.DefaultRequestHeaders.UserAgent.ParseAdd("YajesPlus/1.0");
		return client;
	}

	public GoogleTokens Current
	{
		get
		{
			if (!loaded)
			{
				tokens = store.Load();
				loaded = true;
			}
			return tokens;
		}
	}

	public bool Connected => Current != null;

	// ----- Sign-in -------------------------------------------------------------------------

	/// <summary>Opens Google's consent page in the browser and waits for the loopback redirect. <paramref name="extraScopes"/>
	/// are asked on top of <see cref="GoogleConfig.BaseScopes"/> (incremental authorization: include_granted_scopes keeps
	/// what was allowed before, so the new grant covers both).</summary>
	public async Task<GoogleTokens> SignInAsync(Action<string> openBrowser, CancellationToken cancel, string loginHint = "", params string[] extraScopes)
	{
		string verifier = GooglePkce.NewVerifier();
		string state = GooglePkce.RandomUrlSafe(24);
		TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		try
		{
			int port = ((IPEndPoint)listener.LocalEndpoint).Port;
			string redirect = "http://127.0.0.1:" + port + "/";
			string url = GoogleConfig.AuthEndpoint
				+ "?client_id=" + Uri.EscapeDataString(GoogleConfig.ClientId)
				+ "&redirect_uri=" + Uri.EscapeDataString(redirect)
				+ "&response_type=code"
				+ "&scope=" + Uri.EscapeDataString(string.Join(" ", GoogleConfig.ScopesFor(extraScopes)))
				+ "&code_challenge=" + GooglePkce.Challenge(verifier)
				+ "&code_challenge_method=S256"
				+ "&state=" + state
				+ "&access_type=offline&prompt=consent&include_granted_scopes=true"
				+ "&hl=" + (Ar ? "ar" : "en")
				+ (string.IsNullOrWhiteSpace(loginHint) ? "" : "&login_hint=" + Uri.EscapeDataString(loginHint));
			openBrowser(url);
			Dictionary<string, string> query = await WaitForRedirectAsync(listener, cancel).ConfigureAwait(false);
			query.TryGetValue("error", out string error);
			if (!string.IsNullOrEmpty(error))
			{
				query.TryGetValue("error_description", out string description);
				GoogleErrorKind kind = GoogleErrors.FromOAuth(error, description);
				throw new GoogleException(kind == GoogleErrorKind.Unknown ? GoogleErrorKind.StillInReview : kind, Ar, error);
			}
			if (!query.TryGetValue("state", out string returned) || !GooglePkce.SameState(state, returned))
			{
				throw new GoogleException(GoogleErrorKind.Unknown, Ar, "state mismatch");
			}
			if (!query.TryGetValue("code", out string code) || string.IsNullOrEmpty(code))
			{
				throw new GoogleException(GoogleErrorKind.StillInReview, Ar, "no code");
			}
			JObject token = await PostFormAsync(GoogleConfig.TokenEndpoint, new Dictionary<string, string>
			{
				["code"] = code,
				["client_id"] = GoogleConfig.ClientId,
				["client_secret"] = GoogleConfig.ClientSecret,
				["redirect_uri"] = redirect,
				["grant_type"] = "authorization_code",
				["code_verifier"] = verifier
			}).ConfigureAwait(false);
			GoogleTokens fresh = new GoogleTokens
			{
				AccessToken = token.Value<string>("access_token") ?? "",
				RefreshToken = token.Value<string>("refresh_token") ?? "",
				Scope = token.Value<string>("scope") ?? "",
				ExpiresAtUtc = UtcNow().AddSeconds(token.Value<int?>("expires_in") ?? 3600),
				ConnectedAtUtc = UtcNow()
			};
			if (string.IsNullOrEmpty(fresh.RefreshToken))
			{
				throw new GoogleException(GoogleErrorKind.Unknown, Ar, "no refresh token");
			}
			try
			{
				JObject me = await SendRawAsync(HttpMethod.Get, GoogleConfig.UserInfoEndpoint, null, fresh.AccessToken).ConfigureAwait(false);
				fresh.Email = me.Value<string>("email") ?? "";
				fresh.Name = me.Value<string>("name") ?? "";
			}
			catch (GoogleException)
			{
			}
			store.Save(fresh);
			tokens = fresh;
			loaded = true;
			return fresh;
		}
		finally
		{
			try
			{
				listener.Stop();
			}
			catch (Exception)
			{
			}
		}
	}

	private async Task<Dictionary<string, string>> WaitForRedirectAsync(TcpListener listener, CancellationToken cancel)
	{
		// Browsers open spare (pre)connections that never send a request, so each connection is served on its own.
		TaskCompletionSource<Dictionary<string, string>> result = new TaskCompletionSource<Dictionary<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
		_ = Task.Run(async () =>
		{
			while (!result.Task.IsCompleted)
			{
				TcpClient client;
				try
				{
					client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
				}
				catch (Exception)
				{
					return; // listener stopped
				}
				_ = ServeAsync(client, result);
			}
		});
		Task delay = Task.Delay(TimeSpan.FromSeconds(GoogleConfig.SignInWaitSeconds), cancel);
		Task done = await Task.WhenAny(result.Task, delay).ConfigureAwait(false);
		if (done == result.Task)
		{
			return result.Task.Result;
		}
		if (cancel.IsCancellationRequested)
		{
			throw new GoogleException(GoogleErrorKind.Cancelled, Ar);
		}
		// The browser never came back: most often Google stopped the user on its "not verified / access blocked" page.
		throw new GoogleException(GoogleErrorKind.StillInReview, Ar, "timeout");
	}

	private static async Task ServeAsync(TcpClient client, TaskCompletionSource<Dictionary<string, string>> result)
	{
		try
		{
			using (client)
			{
				NetworkStream stream = client.GetStream();
				string requestLine = await ReadRequestLineAsync(stream).ConfigureAwait(false);
				if (requestLine.Length == 0)
				{
					return;
				}
				string target = ParseRequestTarget(requestLine);
				if (target == null || !(target == "/" || target.StartsWith("/?", StringComparison.Ordinal)))
				{
					await WriteResponseAsync(stream, "404 Not Found", "").ConfigureAwait(false);
					return;
				}
				Dictionary<string, string> query = ParseQuery(target.Length > 2 ? target.Substring(2) : "");
				bool final = query.ContainsKey("code") || query.ContainsKey("error");
				bool ok = query.ContainsKey("code") && !query.ContainsKey("error");
				await WriteResponseAsync(stream, "200 OK", ResultPage(ok)).ConfigureAwait(false);
				if (final)
				{
					result.TrySetResult(query);
				}
			}
		}
		catch (Exception)
		{
			// A broken spare connection must not end the sign-in.
		}
	}

	private static async Task<string> ReadRequestLineAsync(NetworkStream stream)
	{
		byte[] buffer = new byte[8192];
		StringBuilder text = new StringBuilder();
		Task<int> read = stream.ReadAsync(buffer, 0, buffer.Length);
		if (await Task.WhenAny(read, Task.Delay(15000)).ConfigureAwait(false) != read)
		{
			return "";
		}
		int count = read.Result;
		text.Append(Encoding.ASCII.GetString(buffer, 0, Math.Max(0, count)));
		string all = text.ToString();
		int end = all.IndexOf("\r\n", StringComparison.Ordinal);
		return end >= 0 ? all.Substring(0, end) : all;
	}

	public static string ParseRequestTarget(string requestLine)
	{
		string[] parts = (requestLine ?? "").Split(' ');
		if (parts.Length < 2 || parts[0] != "GET")
		{
			return null;
		}
		return parts[1];
	}

	public static Dictionary<string, string> ParseQuery(string query)
	{
		Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string pair in (query ?? "").Split('&'))
		{
			if (pair.Length == 0)
			{
				continue;
			}
			int eq = pair.IndexOf('=');
			string key = Uri.UnescapeDataString((eq < 0 ? pair : pair.Substring(0, eq)).Replace('+', ' '));
			string value = eq < 0 ? "" : Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' '));
			result[key] = value;
		}
		return result;
	}

	private static async Task WriteResponseAsync(NetworkStream stream, string status, string html)
	{
		byte[] body = Encoding.UTF8.GetBytes(html ?? "");
		string head = "HTTP/1.1 " + status + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + body.Length
			+ "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
		byte[] headBytes = Encoding.ASCII.GetBytes(head);
		await stream.WriteAsync(headBytes, 0, headBytes.Length).ConfigureAwait(false);
		await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
		await stream.FlushAsync().ConfigureAwait(false);
	}

	private static string ResultPage(bool ok)
	{
		// The app comes to the front by itself after sign-in; this tab tries to close itself (browsers only allow it
		// for some tabs), and otherwise says the user can close it.
		string en = ok ? "Google is connected. Yajes Plus is open again; this tab closes by itself." : "Google did not finish connecting. Go back to Yajes Plus for details.";
		string ar = ok ? "تم ربط Google. عاد ياجس بلس إلى الواجهة، وستُغلق هذه الصفحة تلقائيًا." : "لم يكتمل ربط Google. عد إلى ياجس بلس لمعرفة التفاصيل.";
		string enLater = "If this tab is still open, you can close it.";
		string arLater = "إذا بقيت هذه الصفحة مفتوحة، يمكنك إغلاقها.";
		string script = ok
			? "<script>(function(){function c(){try{window.open('','_self');}catch(e){}try{window.close();}catch(e){}}setTimeout(c,400);setTimeout(function(){c();var n=document.getElementById('later');if(n)n.hidden=false;},1600);})();</script>"
			: "";
		return "<!doctype html><html><head><meta charset=\"utf-8\"><title>Yajes Plus</title><style>body{font-family:Segoe UI,Tahoma,sans-serif;display:grid;place-items:center;min-height:90vh;margin:0;background:#f6f7fb;color:#101828}main{background:#fff;padding:32px 36px;border-radius:16px;box-shadow:0 8px 30px rgba(16,24,40,.08);max-width:440px;text-align:center}h1{font-size:20px;margin:0 0 12px}p{margin:8px 0;line-height:1.7}.ok{width:44px;height:44px;margin:0 auto 10px;border-radius:50%;display:grid;place-items:center;background:#ecfdf3;color:#067647;font-size:24px}small{color:#667085}</style></head><body><main>"
			+ (ok ? "<div class=\"ok\">&#10003;</div>" : "") + "<h1>Yajes Plus</h1>"
			+ "<p dir=\"rtl\" lang=\"ar\">" + ar + "</p><p lang=\"en\">" + en + "</p>"
			+ (ok ? "<p id=\"later\" hidden><small dir=\"rtl\" lang=\"ar\">" + arLater + "</small><br><small lang=\"en\">" + enLater + "</small></p>" : "")
			+ "</main>" + script + "</body></html>";
	}

	// ----- Tokens ----------------------------------------------------------------------------

	public async Task<string> AccessTokenAsync()
	{
		GoogleTokens current = Current;
		if (current == null)
		{
			throw new GoogleException(GoogleErrorKind.NotConnected, Ar);
		}
		if (current.NeedsReconnect)
		{
			throw new GoogleException(GoogleErrorKind.Reconnect, Ar);
		}
		if (current.AccessValid(UtcNow()))
		{
			return current.AccessToken;
		}
		return await RefreshAsync(force: false).ConfigureAwait(false);
	}

	private async Task<string> RefreshAsync(bool force)
	{
		await refreshGate.WaitAsync().ConfigureAwait(false);
		try
		{
			GoogleTokens current = Current ?? throw new GoogleException(GoogleErrorKind.NotConnected, Ar);
			if (!force && current.AccessValid(UtcNow()))
			{
				return current.AccessToken;
			}
			JObject token;
			try
			{
				token = await PostFormAsync(GoogleConfig.TokenEndpoint, new Dictionary<string, string>
				{
					["client_id"] = GoogleConfig.ClientId,
					["client_secret"] = GoogleConfig.ClientSecret,
					["refresh_token"] = current.RefreshToken,
					["grant_type"] = "refresh_token"
				}).ConfigureAwait(false);
			}
			catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.Reconnect || ex.Kind == GoogleErrorKind.StillInReview)
			{
				// Refresh token expired (7 days while the app is in Testing) or revoked.
				current.NeedsReconnect = true;
				current.AccessToken = "";
				store.Save(current);
				throw new GoogleException(GoogleErrorKind.Reconnect, Ar, ex.Detail);
			}
			current.AccessToken = token.Value<string>("access_token") ?? "";
			current.ExpiresAtUtc = UtcNow().AddSeconds(token.Value<int?>("expires_in") ?? 3600);
			string scope = token.Value<string>("scope");
			if (!string.IsNullOrEmpty(scope))
			{
				current.Scope = scope;
			}
			string rotated = token.Value<string>("refresh_token");
			if (!string.IsNullOrEmpty(rotated))
			{
				current.RefreshToken = rotated;
			}
			store.Save(current);
			return current.AccessToken;
		}
		finally
		{
			refreshGate.Release();
		}
	}

	/// <summary>Revokes the grant at Google (best effort) and forgets the tokens on this PC.</summary>
	public async Task DisconnectAsync()
	{
		GoogleTokens current = Current;
		tokens = null;
		loaded = true;
		store.Clear();
		if (current == null)
		{
			return;
		}
		try
		{
			await PostFormAsync(GoogleConfig.RevokeEndpoint, new Dictionary<string, string> { ["token"] = current.RefreshToken }).ConfigureAwait(false);
		}
		catch (Exception)
		{
		}
	}

	// ----- HTTP ------------------------------------------------------------------------------

	private async Task<JObject> PostFormAsync(string url, Dictionary<string, string> form)
	{
		HttpResponseMessage response;
		string body;
		try
		{
			using (FormUrlEncodedContent content = new FormUrlEncodedContent(form))
			{
				response = await http.PostAsync(url, content).ConfigureAwait(false);
				body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
			}
		}
		catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is WebException)
		{
			throw new GoogleException(GoogleErrorKind.Offline, Ar, ex.Message);
		}
		if (!response.IsSuccessStatusCode)
		{
			string error = "";
			string description = "";
			try
			{
				JObject json = JObject.Parse(body);
				error = json["error"] is JValue ? json.Value<string>("error") : "";
				description = json.Value<string>("error_description") ?? "";
			}
			catch (Exception)
			{
			}
			GoogleErrorKind kind = error.Length > 0 ? GoogleErrors.FromOAuth(error, description) : GoogleErrors.FromApi((int)response.StatusCode, body);
			throw new GoogleException(kind, Ar, error + " " + description);
		}
		return string.IsNullOrWhiteSpace(body) ? new JObject() : JObject.Parse(body);
	}

	private async Task<JObject> SendRawAsync(HttpMethod method, string url, JToken payload, string accessToken)
	{
		HttpResponseMessage response;
		string body;
		try
		{
			using (HttpRequestMessage request = new HttpRequestMessage(method, url))
			{
				request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
				if (payload != null)
				{
					request.Content = new StringContent(payload.ToString(Formatting.None), Encoding.UTF8, "application/json");
				}
				response = await http.SendAsync(request).ConfigureAwait(false);
				body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
			}
		}
		catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is WebException)
		{
			throw new GoogleException(GoogleErrorKind.Offline, Ar, ex.Message);
		}
		if (!response.IsSuccessStatusCode)
		{
			throw new GoogleException(GoogleErrors.FromApi((int)response.StatusCode, body), Ar, ((int)response.StatusCode) + " " + Trim(body));
		}
		if (string.IsNullOrWhiteSpace(body))
		{
			return new JObject();
		}
		JToken parsed = JToken.Parse(body);
		return parsed as JObject ?? new JObject { ["value"] = parsed };
	}

	/// <summary>Authorised call with one refresh on 401 and a short back-off on busy errors.</summary>
	public async Task<JObject> SendAsync(HttpMethod method, string url, JToken payload = null)
	{
		bool refreshed = false;
		for (int attempt = 0; ; attempt++)
		{
			string token = await AccessTokenAsync().ConfigureAwait(false);
			try
			{
				return await SendRawAsync(method, url, payload, token).ConfigureAwait(false);
			}
			catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.Reconnect && !refreshed)
			{
				refreshed = true;
				await RefreshAsync(force: true).ConfigureAwait(false);
			}
			catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.Busy && attempt < 3)
			{
				await Task.Delay(TimeSpan.FromSeconds(2 << attempt)).ConfigureAwait(false);
			}
		}
	}

	private static string Trim(string text)
	{
		text = text ?? "";
		return text.Length > 300 ? text.Substring(0, 300) : text;
	}
}
