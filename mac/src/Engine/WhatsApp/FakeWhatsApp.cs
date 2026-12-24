using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace YajesPlus.Mac.WhatsApp;

/// <summary>
/// A pretend WhatsApp Web page for tests and the CI smoke run (YAJES_FAKE_WA=1). It goes through the same stages as the
/// real page: loading, QR code for a few seconds (YAJES_FAKE_QR_SECONDS, default 3; 0 = already linked), signed in,
/// wa-js and the bridge loaded. Numbers ending in 000 are "not on WhatsApp", 999 fail before the send, 998 fail while
/// sending (unconfirmed); every other number is sent. Nothing leaves the machine.
/// </summary>
internal sealed class FakeWhatsApp : IWhatsApp
{
	// A small QR-looking picture (SVG), only so the app's QR panel has something to show.
	internal const string FakeQr = "data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0yIC0yIDI1IDI1IiBzaGFwZS1yZW5kZXJpbmc9ImNyaXNwRWRnZXMiPjxyZWN0IHg9Ii0yIiB5PSItMiIgd2lkdGg9IjI1IiBoZWlnaHQ9IjI1IiBmaWxsPSIjZmZmIi8+PHBhdGggZD0iTTAgMGgxdjFIMHpNMSAwaDF2MUgxek0yIDBoMXYxSDJ6TTMgMGgxdjFIM3pNNCAwaDF2MUg0ek01IDBoMXYxSDV6TTYgMGgxdjFINnpNOCAwaDF2MUg4ek05IDBoMXYxSDl6TTEwIDBoMXYxSDEwek0xMSAwaDF2MUgxMXpNMTIgMGgxdjFIMTJ6TTE0IDBoMXYxSDE0ek0xNSAwaDF2MUgxNXpNMTYgMGgxdjFIMTZ6TTE3IDBoMXYxSDE3ek0xOCAwaDF2MUgxOHpNMTkgMGgxdjFIMTl6TTIwIDBoMXYxSDIwek0wIDFoMXYxSDB6TTYgMWgxdjFINnpNMTAgMWgxdjFIMTB6TTEyIDFoMXYxSDEyek0xNCAxaDF2MUgxNHpNMjAgMWgxdjFIMjB6TTAgMmgxdjFIMHpNMiAyaDF2MUgyek0zIDJoMXYxSDN6TTQgMmgxdjFINHpNNiAyaDF2MUg2ek05IDJoMXYxSDl6TTEwIDJoMXYxSDEwek0xMiAyaDF2MUgxMnpNMTQgMmgxdjFIMTR6TTE2IDJoMXYxSDE2ek0xNyAyaDF2MUgxN3pNMTggMmgxdjFIMTh6TTIwIDJoMXYxSDIwek0wIDNoMXYxSDB6TTIgM2gxdjFIMnpNMyAzaDF2MUgzek00IDNoMXYxSDR6TTYgM2gxdjFINnpNMTIgM2gxdjFIMTJ6TTE0IDNoMXYxSDE0ek0xNiAzaDF2MUgxNnpNMTcgM2gxdjFIMTd6TTE4IDNoMXYxSDE4ek0yMCAzaDF2MUgyMHpNMCA0aDF2MUgwek0yIDRoMXYxSDJ6TTMgNGgxdjFIM3pNNCA0aDF2MUg0ek02IDRoMXYxSDZ6TTEwIDRoMXYxSDEwek0xMSA0aDF2MUgxMXpNMTIgNGgxdjFIMTJ6TTE0IDRoMXYxSDE0ek0xNiA0aDF2MUgxNnpNMTcgNGgxdjFIMTd6TTE4IDRoMXYxSDE4ek0yMCA0aDF2MUgyMHpNMCA1aDF2MUgwek02IDVoMXYxSDZ6TTEwIDVoMXYxSDEwek0xNCA1aDF2MUgxNHpNMjAgNWgxdjFIMjB6TTAgNmgxdjFIMHpNMSA2aDF2MUgxek0yIDZoMXYxSDJ6TTMgNmgxdjFIM3pNNCA2aDF2MUg0ek01IDZoMXYxSDV6TTYgNmgxdjFINnpNOCA2aDF2MUg4ek0xMSA2aDF2MUgxMXpNMTIgNmgxdjFIMTJ6TTE0IDZoMXYxSDE0ek0xNSA2aDF2MUgxNXpNMTYgNmgxdjFIMTZ6TTE3IDZoMXYxSDE3ek0xOCA2aDF2MUgxOHpNMTkgNmgxdjFIMTl6TTIwIDZoMXYxSDIwek04IDdoMXYxSDh6TTEwIDdoMXYxSDEwek0wIDhoMXYxSDB6TTEgOGgxdjFIMXpNOCA4aDF2MUg4ek0xMCA4aDF2MUgxMHpNMTEgOGgxdjFIMTF6TTEyIDhoMXYxSDEyek0xMyA4aDF2MUgxM3pNMTQgOGgxdjFIMTR6TTE3IDhoMXYxSDE3ek0wIDloMXYxSDB6TTEgOWgxdjFIMXpNMiA5aDF2MUgyek0zIDloMXYxSDN6TTQgOWgxdjFINHpNMTEgOWgxdjFIMTF6TTE3IDloMXYxSDE3ek0xOSA5aDF2MUgxOXpNMSAxMGgxdjFIMXpNMiAxMGgxdjFIMnpNNSAxMGgxdjFINXpNNiAxMGgxdjFINnpNNyAxMGgxdjFIN3pNMTAgMTBoMXYxSDEwek0xNCAxMGgxdjFIMTR6TTE2IDEwaDF2MUgxNnpNMTcgMTBoMXYxSDE3ek0xIDExaDF2MUgxek00IDExaDF2MUg0ek01IDExaDF2MUg1ek02IDExaDF2MUg2ek03IDExaDF2MUg3ek05IDExaDF2MUg5ek0xMCAxMWgxdjFIMTB6TTExIDExaDF2MUgxMXpNMTMgMTFoMXYxSDEzek0xNyAxMWgxdjFIMTd6TTEgMTJoMXYxSDF6TTIgMTJoMXYxSDJ6TTMgMTJoMXYxSDN6TTQgMTJoMXYxSDR6TTYgMTJoMXYxSDZ6TTEwIDEyaDF2MUgxMHpNMTQgMTJoMXYxSDE0ek0xNiAxMmgxdjFIMTZ6TTE3IDEyaDF2MUgxN3pNMTQgMTNoMXYxSDE0ek0xOCAxM2gxdjFIMTh6TTE5IDEzaDF2MUgxOXpNMjAgMTNoMXYxSDIwek0wIDE0aDF2MUgwek0xIDE0aDF2MUgxek0yIDE0aDF2MUgyek0zIDE0aDF2MUgzek00IDE0aDF2MUg0ek01IDE0aDF2MUg1ek02IDE0aDF2MUg2ek05IDE0aDF2MUg5ek0xMiAxNGgxdjFIMTJ6TTE0IDE0aDF2MUgxNHpNMTggMTRoMXYxSDE4ek0xOSAxNGgxdjFIMTl6TTAgMTVoMXYxSDB6TTYgMTVoMXYxSDZ6TTggMTVoMXYxSDh6TTExIDE1aDF2MUgxMXpNMTUgMTVoMXYxSDE1ek0xNiAxNWgxdjFIMTZ6TTE3IDE1aDF2MUgxN3pNMTkgMTVoMXYxSDE5ek0yMCAxNWgxdjFIMjB6TTAgMTZoMXYxSDB6TTIgMTZoMXYxSDJ6TTMgMTZoMXYxSDN6TTQgMTZoMXYxSDR6TTYgMTZoMXYxSDZ6TTggMTZoMXYxSDh6TTkgMTZoMXYxSDl6TTExIDE2aDF2MUgxMXpNMTIgMTZoMXYxSDEyek0xNiAxNmgxdjFIMTZ6TTE4IDE2aDF2MUgxOHpNMCAxN2gxdjFIMHpNMiAxN2gxdjFIMnpNMyAxN2gxdjFIM3pNNCAxN2gxdjFINHpNNiAxN2gxdjFINnpNOCAxN2gxdjFIOHpNOSAxN2gxdjFIOXpNMTAgMTdoMXYxSDEwek0xMSAxN2gxdjFIMTF6TTEyIDE3aDF2MUgxMnpNMTQgMTdoMXYxSDE0ek0xNiAxN2gxdjFIMTZ6TTE3IDE3aDF2MUgxN3pNMTggMTdoMXYxSDE4ek0xOSAxN2gxdjFIMTl6TTIwIDE3aDF2MUgyMHpNMCAxOGgxdjFIMHpNMiAxOGgxdjFIMnpNMyAxOGgxdjFIM3pNNCAxOGgxdjFINHpNNiAxOGgxdjFINnpNMTAgMThoMXYxSDEwek0xNCAxOGgxdjFIMTR6TTE4IDE4aDF2MUgxOHpNMTkgMThoMXYxSDE5ek0yMCAxOGgxdjFIMjB6TTAgMTloMXYxSDB6TTYgMTloMXYxSDZ6TTkgMTloMXYxSDl6TTEwIDE5aDF2MUgxMHpNMTEgMTloMXYxSDExek0xMyAxOWgxdjFIMTN6TTE0IDE5aDF2MUgxNHpNMTUgMTloMXYxSDE1ek0xOSAxOWgxdjFIMTl6TTAgMjBoMXYxSDB6TTEgMjBoMXYxSDF6TTIgMjBoMXYxSDJ6TTMgMjBoMXYxSDN6TTQgMjBoMXYxSDR6TTUgMjBoMXYxSDV6TTYgMjBoMXYxSDZ6TTggMjBoMXYxSDh6TTkgMjBoMXYxSDl6TTEwIDIwaDF2MUgxMHpNMTEgMjBoMXYxSDExek0xMiAyMGgxdjFIMTJ6TTEzIDIwaDF2MUgxM3pNMTQgMjBoMXYxSDE0ek0xNSAyMGgxdjFIMTV6IiBmaWxsPSIjMTExIi8+PC9zdmc+";

	private readonly object sync = new object();

	private readonly List<KeyValuePair<string, int>> acks = new List<KeyValuePair<string, int>>();

	private readonly TimeSpan qrFor;

	private readonly int sendDelayMs;

	private DateTime startedAt;

	private bool library;

	private bool bridge;

	private int sentCount;

	private static int allSent;

	public FakeWhatsApp(TimeSpan? qrFor = null, int sendDelayMs = 150)
	{
		this.qrFor = qrFor ?? TimeSpan.FromSeconds(int.TryParse(Environment.GetEnvironmentVariable("YAJES_FAKE_QR_SECONDS"), out int seconds) ? seconds : 3);
		this.sendDelayMs = sendDelayMs;
	}

	public bool Alive { get; private set; }

	public int SentCount => Volatile.Read(ref sentCount);

	public List<string> Sent { get; } = new List<string>();

	public Task StartAsync()
	{
		startedAt = DateTime.UtcNow;
		Alive = true;
		return Task.CompletedTask;
	}

	private bool SignedIn => DateTime.UtcNow - startedAt >= qrFor;

	public Task<WaProbe> ProbeAsync()
	{
		if (!Alive)
		{
			return Task.FromResult(new WaProbe { Error = "closed" });
		}
		bool loading = DateTime.UtcNow - startedAt < TimeSpan.FromMilliseconds(300);
		return Task.FromResult(new WaProbe
		{
			Valid = true,
			Dom = loading ? "loading" : SignedIn ? "chats" : "qr",
			Loader = !loading,
			WaVersion = "2.3000.fake",
			Wpp = library ? "ready" : "missing",
			Auth = library ? SignedIn : (bool?)null,
			Bridge = bridge ? WaReadiness.BridgeVersion : 0
		});
	}

	public Task<bool> ActAsync(WaAction action)
	{
		if (action == WaAction.InjectLibrary)
		{
			library = true;
		}
		else if (action == WaAction.InjectBridge && library)
		{
			bridge = true;
		}
		return Task.FromResult(true);
	}

	public Task<string> QrImageAsync()
	{
		return Task.FromResult(Alive && !SignedIn ? FakeQr : null);
	}

	public Task<string> MyNumberAsync()
	{
		return Task.FromResult(SignedIn ? "966500000001" : "");
	}

	public async Task<WaJsResult.Send> SendTextAsync(string number, string text, bool linkPreview)
	{
		await Task.Delay(sendDelayMs);
		string digits = Contacts.PhoneNormalizer.Digits(number ?? "");
		if (!SignedIn || !bridge)
		{
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedBeforeSend, Why = "not ready" };
		}
		if (digits.EndsWith("000", StringComparison.Ordinal))
		{
			return new WaJsResult.Send { State = WaJsResult.SendState.NotOnWhatsApp };
		}
		if (digits.EndsWith("999", StringComparison.Ordinal))
		{
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedBeforeSend, Why = "check failed" };
		}
		if (digits.EndsWith("998", StringComparison.Ordinal))
		{
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedWhileSending, Why = "no answer" };
		}
		Interlocked.Increment(ref sentCount);
		// Unique across every pretend page (several accounts), as WhatsApp's own message keys are.
		string key = "FAKE" + Interlocked.Increment(ref allSent).ToString("D6");
		lock (sync)
		{
			Sent.Add(digits + "|" + text);
			acks.Add(new KeyValuePair<string, int>(key, 2));
		}
		return new WaJsResult.Send { State = WaJsResult.SendState.Sent, MessageId = "true_" + digits + "@c.us_" + key, Key = key, Ack = 1 };
	}

	public Task<List<KeyValuePair<string, int>>> TakeAcksAsync()
	{
		lock (sync)
		{
			List<KeyValuePair<string, int>> copy = new List<KeyValuePair<string, int>>(acks);
			acks.Clear();
			return Task.FromResult(copy);
		}
	}

	public void Show()
	{
	}

	public void Dispose()
	{
		Alive = false;
	}
}
