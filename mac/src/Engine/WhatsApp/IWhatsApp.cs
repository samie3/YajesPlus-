using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace YajesPlus.Mac.WhatsApp;

/// <summary>One WhatsApp Web page the app sends through. The real one is Chrome driven by Selenium
/// (<see cref="ChromeWhatsApp"/>); tests and the CI smoke run use <see cref="FakeWhatsApp"/>.</summary>
internal interface IWhatsApp : IDisposable
{
	/// <summary>Opens the page (starts Chrome). Throws when it cannot.</summary>
	Task StartAsync();

	bool Alive { get; }

	/// <summary>One look at the page (assets/wa/wa-probe.js). Never throws.</summary>
	Task<WaProbe> ProbeAsync();

	/// <summary>Loads wa-js or the bridge into the page. False when it could not.</summary>
	Task<bool> ActAsync(WaAction action);

	/// <summary>The QR code shown by WhatsApp Web as a PNG data URL, or null when there is none.</summary>
	Task<string> QrImageAsync();

	/// <summary>The signed-in account's own number (digits), or "" when unknown.</summary>
	Task<string> MyNumberAsync();

	Task<WaJsResult.Send> SendTextAsync(string number, string text, bool linkPreview);

	/// <summary>Delivered / read ticks collected by the bridge since the last call (message key, ack).</summary>
	Task<List<KeyValuePair<string, int>>> TakeAcksAsync();

	/// <summary>Brings the WhatsApp window to the front (for "Show WhatsApp").</summary>
	void Show();
}
