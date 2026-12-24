using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace YajesPlus.Mac.WhatsApp;

/// <summary>
/// The one WhatsApp Web page of the Mac app and what it is doing. A background loop looks at the page about once a
/// second (wa-probe.js, rules in WaReadiness: the Windows app's own rules), loads wa-js and the bridge as soon as
/// WhatsApp's loader is there (also on the QR page, so sending is ready right after the scan), reads the QR code for
/// the app's QR panel, collects delivered / read ticks, and starts Chrome again if it was closed while it is needed.
/// </summary>
internal sealed class WaSession : IDisposable
{
	public const string Off = "off";
	public const string Starting = "starting";
	public const string Loading = "loading";
	public const string Qr = "qr";
	public const string Elsewhere = "elsewhere";
	public const string SignedIn = "signedin";
	public const string Ready = "ready";
	public const string Failed = "failed";

	/// <summary>Opens one WhatsApp Web page for a Chrome profile folder (one folder per WhatsApp account).</summary>
	public static Func<string, IWhatsApp> Factory = DefaultFactory;

	private static IWhatsApp DefaultFactory(string profile)
	{
		return Environment.GetEnvironmentVariable("YAJES_FAKE_WA") == "1" ? new FakeWhatsApp() : new ChromeWhatsApp(profile);
	}

	/// <summary>The Chrome profile folder of this account (the phone link lives there).</summary>
	public string Profile { get; }

	/// <summary>The account this page belongs to, for the log.</summary>
	public string Label { get; }

	public WaSession(string profile = null, string label = "")
	{
		Profile = string.IsNullOrEmpty(profile) ? MacPaths.ChromeProfile : profile;
		Label = label ?? "";
	}

	/// <summary>Opening was asked for (Connect, a campaign) and not stopped since.</summary>
	public bool Wanted => wanted;

	private readonly object sync = new object();

	private readonly SemaphoreSlim wake = new SemaphoreSlim(0);

	private IWhatsApp page;

	private Task loop;

	private volatile bool wanted;

	private volatile bool disposed;

	private int libraryLoads;

	private DateTime lastAcks = DateTime.MinValue;

	private readonly List<DateTime> restarts = new List<DateTime>();

	public string Stage { get; private set; } = Off;

	/// <summary>The QR code as a data URL while the page shows one.</summary>
	public string QrImage { get; private set; }

	/// <summary>Why the page could not be opened ("chrome" = Chrome could not be started), with the technical detail.</summary>
	public string ErrorCode { get; private set; } = "";

	public string ErrorDetail { get; private set; } = "";

	public string WaVersion { get; private set; } = "";

	/// <summary>The last look at the page, for the log and the CI check (dom, wa-js, bridge).</summary>
	public string LastProbe { get; private set; } = "";

	/// <summary>When the page was last looked at (UTC), for the accounts' "checked" time.</summary>
	public DateTime LastLook { get; private set; } = DateTime.MinValue;

	/// <summary>Raised (on a background thread) when the stage, the QR code or the error changed.</summary>
	public event Action Changed;

	/// <summary>Delivered / read ticks from the page (message key, ack).</summary>
	public event Action<List<KeyValuePair<string, int>>> AcksReceived;

	public IWhatsApp Page => page;

	public bool IsReady => Stage == Ready && page != null && page.Alive;

	/// <summary>The sidebar's connection value: connected, qr, connecting or disconnected.</summary>
	public string Connection
	{
		get
		{
			switch (Stage)
			{
			case Ready:
				return "connected";
			case Qr:
			case Elsewhere:
				return "qr";
			case Starting:
			case Loading:
			case SignedIn:
				return "connecting";
			default:
				return "disconnected";
			}
		}
	}

	/// <summary>The run card's connection value (the Windows run's names).</summary>
	public string RunConnection
	{
		get
		{
			switch (Stage)
			{
			case Ready:
				return "connected";
			case SignedIn:
				return "preparing";
			case Qr:
				return "signin";
			case Elsewhere:
				return "elsewhere";
			case Starting:
			case Loading:
				return "connecting";
			case Failed:
				return "failed";
			default:
				return "idle";
			}
		}
	}

	/// <summary>Opens WhatsApp Web (once) and keeps it open. Safe to call any number of times.</summary>
	public void Start()
	{
		lock (sync)
		{
			wanted = true;
			if (Stage == Failed)
			{
				ErrorCode = "";
				ErrorDetail = "";
				restarts.Clear();
				SetStage(Off);
			}
			if (loop == null || loop.IsCompleted)
			{
				loop = Task.Run(RunAsync);
			}
		}
		wake.Release();
	}

	public void Show()
	{
		try
		{
			page?.Show();
		}
		catch (Exception ex)
		{
			MacLog.Error("wa.show", ex);
		}
	}

	/// <summary>Waits until the page is signed in and ready to send. False when cancelled or when the page failed.</summary>
	public async Task<bool> WaitReadyAsync(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			if (IsReady)
			{
				return true;
			}
			if (Stage == Failed)
			{
				return false;
			}
			try
			{
				await Task.Delay(300, token);
			}
			catch (TaskCanceledException)
			{
				return false;
			}
		}
		return false;
	}

	private void SetStage(string stage)
	{
		if (Stage == stage)
		{
			return;
		}
		MacLog.Write("page", (Label.Length > 0 ? Label + ": " : "") + Stage + " -> " + stage);
		Stage = stage;
		if (stage != Qr)
		{
			QrImage = null;
		}
		Raise();
	}

	private void Raise()
	{
		try
		{
			Changed?.Invoke();
		}
		catch (Exception ex)
		{
			MacLog.Error("wa.changed", ex);
		}
	}

	private async Task RunAsync()
	{
		while (!disposed)
		{
			try
			{
				if (page == null || !page.Alive)
				{
					if (page != null)
					{
						MacLog.Write("page", "WhatsApp page closed");
						DisposePage();
					}
					if (!wanted || Stage == Failed)
					{
						if (Stage != Failed)
						{
							SetStage(Off);
						}
						await wake.WaitAsync(TimeSpan.FromSeconds(5));
						continue;
					}
					if (!AllowRestart())
					{
						Fail("closed", "WhatsApp was closed again and again");
						continue;
					}
					SetStage(Starting);
					IWhatsApp fresh = null;
					try
					{
						fresh = Factory(Profile);
						await fresh.StartAsync();
					}
					catch (Exception ex)
					{
						fresh?.Dispose();
						MacLog.Error("chrome.start", ex);
						Fail("chrome", ex.Message);
						continue;
					}
					page = fresh;
					libraryLoads = 0;
				}
				WaProbe look = await page.ProbeAsync();
				LastProbe = look.ToString();
				LastLook = DateTime.UtcNow;
				WaStage stage = WaReadiness.Classify(look);
				if (look.WaVersion != null)
				{
					WaVersion = look.WaVersion;
				}
				WaAction action = WaReadiness.NextAction(look);
				if (action == WaAction.InjectLibrary)
				{
					if (libraryLoads < WaReadiness.Waiter.MaxLibraryInjections * 3)
					{
						libraryLoads++;
						await page.ActAsync(action);
					}
				}
				else if (action == WaAction.InjectBridge)
				{
					await page.ActAsync(action);
				}
				string next = stage switch
				{
					WaStage.Ready => Ready,
					WaStage.SignedIn => SignedIn,
					WaStage.QrCode => Qr,
					WaStage.OtherWindow => Elsewhere,
					_ => Loading
				};
				if (look.Wpp == "missing" && next != Qr)
				{
					// A new page load (reload after sign-in or sign-out): wa-js may be loaded again.
					if (next == Loading)
					{
						libraryLoads = 0;
					}
				}
				SetStage(next);
				if (next == Qr)
				{
					string image = await page.QrImageAsync();
					if (image != null && image != QrImage)
					{
						QrImage = image;
						Raise();
					}
				}
				if (next == Ready)
				{
					if (DateTime.UtcNow - lastAcks > TimeSpan.FromSeconds(8))
					{
						lastAcks = DateTime.UtcNow;
						List<KeyValuePair<string, int>> acks = await page.TakeAcksAsync();
						if (acks.Count > 0)
						{
							AcksReceived?.Invoke(acks);
						}
					}
				}
				await wake.WaitAsync(next == Ready ? 2000 : 700);
			}
			catch (Exception ex)
			{
				MacLog.Error("wa.loop", ex);
				await Task.Delay(1000);
			}
		}
	}

	private bool AllowRestart()
	{
		DateTime now = DateTime.UtcNow;
		restarts.RemoveAll(at => now - at > TimeSpan.FromMinutes(5));
		if (restarts.Count >= 4)
		{
			return false;
		}
		restarts.Add(now);
		return true;
	}

	private void Fail(string code, string detail)
	{
		ErrorCode = code;
		ErrorDetail = detail ?? "";
		wanted = false;
		SetStage(Failed);
		Raise();
	}

	private void DisposePage()
	{
		IWhatsApp old = page;
		page = null;
		try
		{
			old?.Dispose();
		}
		catch (Exception)
		{
		}
	}

	/// <summary>Closes Chrome (the phone link stays in the Chrome profile).</summary>
	public void Stop()
	{
		wanted = false;
		DisposePage();
		SetStage(Off);
	}

	public void Dispose()
	{
		disposed = true;
		wanted = false;
		wake.Release();
		DisposePage();
	}
}
