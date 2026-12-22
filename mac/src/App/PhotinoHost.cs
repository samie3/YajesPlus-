using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Photino.NET;
using YajesPlus.Mac.Bridge;

namespace YajesPlus.Mac.App;

/// <summary>The Mac window: Photino (WKWebView) with the native title bar, the interface from the local page server and
/// the bridge through Photino's window.external messages.</summary>
internal sealed class PhotinoHost : IAppHost
{
	private PhotinoWindow window;

	private bool maximized;

	public Router Router { get; set; }

	/// <summary>Called on the first message from a page (the page loaded and its script runs): used by --smoke-window.</summary>
	public Action<string> FirstMessage { get; set; }

	private bool sawMessage;

	/// <summary>Called when the page answered a "mac-ping" (both directions of the bridge work): used by --smoke-window.</summary>
	public Action Pong { get; set; }

	public PhotinoWindow Create(string url, string title)
	{
		string icon = Path.Combine(AppContext.BaseDirectory, "mac-web", "AppIcon.png");
		window = new PhotinoWindow()
			.SetTitle(title)
			.SetUseOsDefaultSize(false)
			.SetSize(new Size(1280, 840))
			.SetMinSize(980, 660)
			.Center()
			.SetResizable(true)
			.SetContextMenuEnabled(Environment.GetEnvironmentVariable("YAJES_DEVTOOLS") == "1")
			.SetDevToolsEnabled(Environment.GetEnvironmentVariable("YAJES_DEVTOOLS") == "1")
			.SetJavascriptClipboardAccessEnabled(true)
			.RegisterWebMessageReceivedHandler((sender, message) =>
			{
				if (message != null && message.Contains("\"mac-pong\""))
				{
					Pong?.Invoke();
					return;
				}
				if (!sawMessage)
				{
					sawMessage = true;
					FirstMessage?.Invoke(message);
				}
				Router?.Handle(message);
			})
			.Load(new Uri(url));
		if (!MacPaths.IsMac && File.Exists(icon))
		{
			// The Mac uses the bundle's AppIcon.icns.
			window.SetIconFile(icon);
		}
		return window;
	}

	public void Post(string json)
	{
		try
		{
			window?.SendWebMessage(json);
		}
		catch (Exception ex)
		{
			MacLog.Error("window.post", ex);
		}
	}

	public async Task<string> PickFileAsync(string title, string[] extensions)
	{
		if (window == null)
		{
			return null;
		}
		string[] chosen = await window.ShowOpenFileAsync(title, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), false, new[] { ("Numbers", extensions.Select(e => "*." + e).ToArray()) });
		return chosen != null && chosen.Length > 0 && !string.IsNullOrEmpty(chosen[0]) ? chosen[0] : null;
	}

	public string ReadClipboard()
	{
		return MacPlatform.ReadClipboard();
	}

	public void Minimize()
	{
		window?.SetMinimized(true);
	}

	public void ToggleMaximize()
	{
		maximized = !maximized;
		window?.SetMaximized(maximized);
	}

	public void Close()
	{
		try
		{
			window?.Close();
		}
		catch (Exception ex)
		{
			MacLog.Error("window.close", ex);
		}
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
