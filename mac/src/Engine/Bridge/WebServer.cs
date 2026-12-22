using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace YajesPlus.Mac.Bridge;

/// <summary>
/// Serves the shared web interface (WebUI, the Windows app's files) to the Mac window from http://127.0.0.1:&lt;random
/// port&gt; (loopback only), and adds the Mac files (mac-shim.js, mac.css) to index.html and activate.html. Only static
/// files: the bridge itself goes through the window (Photino), never through this server, unless the developer
/// "--serve" mode is on (then /__bridge and /__events carry it, guarded by a random token).
/// </summary>
public sealed class WebServer : IDisposable
{
	private static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		[".html"] = "text/html; charset=utf-8",
		[".js"] = "text/javascript; charset=utf-8",
		[".css"] = "text/css; charset=utf-8",
		[".json"] = "application/json; charset=utf-8",
		[".svg"] = "image/svg+xml",
		[".png"] = "image/png",
		[".jpg"] = "image/jpeg",
		[".ico"] = "image/x-icon",
		[".woff2"] = "font/woff2",
		[".woff"] = "font/woff",
		[".ttf"] = "font/ttf",
		[".txt"] = "text/plain; charset=utf-8"
	};

	private readonly string webRoot;

	private readonly string macRoot;

	private readonly HttpListener listener = new HttpListener();

	private readonly List<BlockingCollection<string>> clients = new List<BlockingCollection<string>>();

	private CancellationTokenSource stop = new CancellationTokenSource();

	public int Port { get; private set; }

	/// <summary>Set to carry the bridge over HTTP (developer --serve mode and tests); null in the app.</summary>
	public Router HttpBridge { get; set; }

	public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

	public string BaseUrl => "http://127.0.0.1:" + Port + "/";

	public WebServer(string webRoot, string macRoot)
	{
		this.webRoot = Path.GetFullPath(webRoot);
		this.macRoot = Path.GetFullPath(macRoot);
	}

	public void Start(int port = 0)
	{
		Exception last = null;
		for (int attempt = 0; attempt < 10; attempt++)
		{
			int chosen = port > 0 ? port : FreePort();
			try
			{
				listener.Prefixes.Clear();
				listener.Prefixes.Add("http://127.0.0.1:" + chosen + "/");
				listener.Start();
				Port = chosen;
				_ = Task.Run(AcceptLoop);
				return;
			}
			catch (Exception ex)
			{
				last = ex;
				if (port > 0)
				{
					break;
				}
			}
		}
		throw new InvalidOperationException("The local page server could not start: " + last?.Message, last);
	}

	private static int FreePort()
	{
		TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
		probe.Start();
		int port = ((IPEndPoint)probe.LocalEndpoint).Port;
		probe.Stop();
		return port;
	}

	/// <summary>Sends a message to every page connected over HTTP (--serve mode).</summary>
	public void Broadcast(string json)
	{
		lock (clients)
		{
			foreach (BlockingCollection<string> client in clients)
			{
				client.TryAdd(json);
			}
		}
	}

	private async Task AcceptLoop()
	{
		while (listener.IsListening && !stop.IsCancellationRequested)
		{
			HttpListenerContext context;
			try
			{
				context = await listener.GetContextAsync();
			}
			catch (Exception)
			{
				return;
			}
			_ = Task.Run(() => Serve(context));
		}
	}

	private void Serve(HttpListenerContext context)
	{
		HttpListenerResponse response = context.Response;
		try
		{
			string path = Uri.UnescapeDataString(context.Request.Url?.AbsolutePath ?? "/");
			response.Headers["Cache-Control"] = "no-store";
			response.Headers["X-Content-Type-Options"] = "nosniff";
			if (path == "/" || path.Length == 0)
			{
				response.Redirect("/index.html");
				response.Close();
				return;
			}
			if (path == "/__bridge" || path == "/__events")
			{
				ServeBridge(context, path);
				return;
			}
			string file = path.StartsWith("/__mac/", StringComparison.Ordinal)
				? Resolve(macRoot, path.Substring("/__mac/".Length))
				: Resolve(webRoot, path.TrimStart('/'));
			if (file == null || !File.Exists(file))
			{
				response.StatusCode = 404;
				response.Close();
				return;
			}
			string extension = Path.GetExtension(file);
			response.ContentType = Types.TryGetValue(extension, out string type) ? type : "application/octet-stream";
			byte[] body = File.ReadAllBytes(file);
			string name = Path.GetFileName(file);
			if (file.StartsWith(webRoot, StringComparison.Ordinal) && (name == "index.html" || name == "activate.html"))
			{
				body = Encoding.UTF8.GetBytes(Inject(Encoding.UTF8.GetString(body)));
			}
			response.ContentLength64 = body.Length;
			response.OutputStream.Write(body, 0, body.Length);
			response.Close();
		}
		catch (Exception ex)
		{
			MacLog.Error("web", ex);
			try
			{
				response.StatusCode = 500;
				response.Close();
			}
			catch (Exception)
			{
			}
		}
	}

	/// <summary>A file inside the folder, or null for anything that tries to leave it.</summary>
	private static string Resolve(string folder, string relative)
	{
		string full = Path.GetFullPath(Path.Combine(folder, relative.Replace('\\', '/')));
		string prefix = folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar;
		return full.StartsWith(prefix, StringComparison.Ordinal) ? full : null;
	}

	/// <summary>Adds the Mac bridge (before app.js runs) and the Mac styles (after the page's own) to a page.</summary>
	internal string Inject(string html)
	{
		string config = "<script>window.__YAJES_MAC={token:" + (HttpBridge != null ? "\"" + Token + "\"" : "null") + ",version:\"" + GetType().Assembly.GetName().Version?.ToString(3) + "\"};</script>";
		string head = config + "<script src=\"/__mac/mac-shim.js\"></script>";
		int at = html.IndexOf("<head>", StringComparison.OrdinalIgnoreCase);
		html = at >= 0 ? html.Insert(at + "<head>".Length, head) : head + html;
		int end = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
		string css = "<link rel=\"stylesheet\" href=\"/__mac/mac.css\">";
		return end >= 0 ? html.Insert(end, css) : html + css;
	}

	private void ServeBridge(HttpListenerContext context, string path)
	{
		HttpListenerResponse response = context.Response;
		if (HttpBridge == null || context.Request.QueryString["token"] != Token)
		{
			response.StatusCode = 403;
			response.Close();
			return;
		}
		if (path == "/__bridge" && context.Request.HttpMethod == "POST")
		{
			string body;
			using (StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
			{
				body = reader.ReadToEnd();
			}
			HttpBridge.Handle(body);
			response.StatusCode = 204;
			response.Close();
			return;
		}
		if (path == "/__events")
		{
			BlockingCollection<string> queue = new BlockingCollection<string>();
			lock (clients)
			{
				clients.Add(queue);
			}
			response.ContentType = "text/event-stream";
			response.SendChunked = true;
			try
			{
				using StreamWriter writer = new StreamWriter(response.OutputStream, new UTF8Encoding(false));
				writer.Write(": connected\n\n");
				writer.Flush();
				while (!stop.IsCancellationRequested)
				{
					if (queue.TryTake(out string message, 15000, stop.Token))
					{
						writer.Write("data: " + message.Replace("\n", "\\n") + "\n\n");
					}
					else
					{
						writer.Write(": ping\n\n");
					}
					writer.Flush();
				}
			}
			catch (Exception)
			{
			}
			finally
			{
				lock (clients)
				{
					clients.Remove(queue);
				}
				try
				{
					response.Close();
				}
				catch (Exception)
				{
				}
			}
			return;
		}
		response.StatusCode = 404;
		response.Close();
	}

	public void Dispose()
	{
		stop.Cancel();
		try
		{
			listener.Stop();
			listener.Close();
		}
		catch (Exception)
		{
		}
	}
}
