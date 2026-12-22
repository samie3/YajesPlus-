using System.Threading.Tasks;

namespace YajesPlus.Mac.Bridge;

/// <summary>What the bridge needs from the window it lives in (Photino on the Mac, a browser tab in --serve mode).</summary>
public interface IAppHost
{
	/// <summary>Sends one JSON message to the page (any thread).</summary>
	void Post(string json);

	/// <summary>Native "open file" dialog; null when cancelled.</summary>
	Task<string> PickFileAsync(string title, string[] extensions);

	/// <summary>Plain text on the clipboard ("" when none).</summary>
	string ReadClipboard();

	void Minimize();

	void ToggleMaximize();

	void Close();

	/// <summary>Opens a web page or mail link in the default browser / mail app.</summary>
	void OpenExternal(string url);

	/// <summary>Opens a folder in Finder.</summary>
	void OpenFolder(string path);
}
