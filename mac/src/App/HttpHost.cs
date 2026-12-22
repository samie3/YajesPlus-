using System;
using System.Threading.Tasks;
using YajesPlus.Mac.Bridge;

namespace YajesPlus.Mac.App;

/// <summary>Developer "--serve" mode: the interface in any browser at http://127.0.0.1:port, the bridge over HTTP.</summary>
internal sealed class HttpHost : IAppHost
{
	private readonly WebServer server;

	public HttpHost(WebServer server)
	{
		this.server = server;
	}

	public void Post(string json)
	{
		server.Broadcast(json);
	}

	public Task<string> PickFileAsync(string title, string[] extensions)
	{
		string chosen = Environment.GetEnvironmentVariable("YAJES_TEST_FILE");
		if (!string.IsNullOrEmpty(chosen))
		{
			return Task.FromResult(chosen);
		}
		if (MacPaths.IsMac)
		{
			string path = MacPlatform.Run("/usr/bin/osascript", "-e 'POSIX path of (choose file with prompt \"" + title.Replace("\"", "") + "\")'", 600000).Trim();
			return Task.FromResult(path.Length > 0 ? path : null);
		}
		return Task.FromResult<string>(null);
	}

	public string ReadClipboard()
	{
		return MacPlatform.ReadClipboard();
	}

	public void Minimize()
	{
	}

	public void ToggleMaximize()
	{
	}

	public void Close()
	{
	}

	public void OpenExternal(string url)
	{
		MacPlatform.OpenUrl(url);
	}

	public void OpenFolder(string path)
	{
		MacPlatform.Open(path);
	}
}
