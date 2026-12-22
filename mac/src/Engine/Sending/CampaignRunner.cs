using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Sending;

/// <summary>
/// Sends one run, one recipient at a time, at the chosen pace: waits for WhatsApp (QR scan when needed), then for each
/// recipient fills the message ([NAME], spintax: MessageVariables.Fill, the Windows function), sends it through the
/// bridge (which checks the number first), records the outcome and waits the pace's random gap, with the longer break
/// every N recipients. Pause / Resume / Stop take effect within a fraction of a second, also during a wait. Signed out
/// in the middle: the run waits for WhatsApp again. Every step is saved, so a crash never sends a message twice.
/// </summary>
internal sealed class CampaignRunner
{
	private readonly WaSession session;

	private readonly SendingPace pace;

	private readonly bool linkPreview;

	private readonly Stopwatch active = new Stopwatch();

	private readonly Random random = new Random();

	private double activeBefore;

	private volatile bool pauseRequested;

	private volatile bool stopRequested;

	public CampaignRun Run { get; }

	public Task Completion { get; private set; } = Task.CompletedTask;

	public RunTarget Current { get; private set; }

	public string Problem { get; private set; } = "";

	/// <summary>Raised (on a background thread) after every change worth showing.</summary>
	public event Action Changed;

	public CampaignRunner(CampaignRun run, WaSession session, SendingPace pace, bool linkPreview)
	{
		Run = run;
		this.session = session;
		this.pace = pace;
		this.linkPreview = linkPreview;
		activeBefore = run.ActiveSeconds;
	}

	public double ActiveSeconds => activeBefore + active.Elapsed.TotalSeconds;

	public bool StopRequested => stopRequested;

	public void Start()
	{
		Completion = Task.Run(LoopAsync);
	}

	public void Pause()
	{
		if (!Run.Finished)
		{
			pauseRequested = true;
			Raise();
		}
	}

	public void Resume()
	{
		pauseRequested = false;
		Raise();
	}

	public void Stop()
	{
		stopRequested = true;
		pauseRequested = false;
		if (!Run.Finished && Run.State != "waiting")
		{
			Run.State = "stopping";
		}
		Raise();
	}

	/// <summary>Seconds left at this pace (the Windows formula), -1 when unknown.</summary>
	public double Eta()
	{
		int done = Run.Targets.Count(t => t.State == RunTarget.Done);
		int remaining = Run.Targets.Count - done;
		double perItem = (pace.WaitFrom + pace.WaitTo) / 2.0 + (pace.PauseEvery > 0 ? (pace.PauseFrom + pace.PauseTo) / 2.0 / pace.PauseEvery : 0) + 3;
		if (done >= 3 && ActiveSeconds > 0)
		{
			perItem = ActiveSeconds / done;
		}
		return remaining > 0 ? Math.Round(perItem * remaining) : 0;
	}

	private void Raise()
	{
		try
		{
			Changed?.Invoke();
		}
		catch (Exception ex)
		{
			MacLog.Error("run.changed", ex);
		}
	}

	private void Save()
	{
		Run.ActiveSeconds = ActiveSeconds;
		try
		{
			Run.Save();
		}
		catch (Exception ex)
		{
			MacLog.Error("run.save", ex);
		}
	}

	private void SetState(string state)
	{
		if (Run.State == state)
		{
			return;
		}
		Run.State = state;
		if (state == "running")
		{
			active.Start();
		}
		else
		{
			active.Stop();
		}
		Save();
		Raise();
	}

	private async Task LoopAsync()
	{
		try
		{
			MacLog.Write("run", "run " + Run.Id + " for " + Run.Targets.Count + " recipient(s), pace " + pace.Preset);
			Save();
			session.Start();
			Action onSession = Raise;
			session.Changed += onSession;
			try
			{
				if (!await WaitForWhatsAppAsync())
				{
					if (Run.Targets.All(t => t.State != RunTarget.Done || t.Reason == "SafeMode_Ignored"))
					{
						// Nothing was sent: the run is simply cancelled.
						Run.State = "cancelled";
						Run.FinishedAt = DateTime.UtcNow;
						try
						{
							System.IO.File.Delete(Run.FilePath);
						}
						catch (Exception)
						{
						}
						MacLog.Write("run", "cancelled before sending");
						Raise();
						return;
					}
				}
				Run.StartedAt ??= DateTime.UtcNow;
				int handled = 0;
				foreach (RunTarget target in Run.Targets.Where(t => t.State == RunTarget.Pending).ToList())
				{
					if (!await CheckpointAsync())
					{
						break;
					}
					await SendOneAsync(target);
					handled++;
					bool more = Run.Targets.Any(t => t.State == RunTarget.Pending);
					if (!more || stopRequested)
					{
						continue;
					}
					int waitMs = RandomMs(pace.WaitFrom, pace.WaitTo);
					if (pace.PauseEvery > 0 && handled % pace.PauseEvery == 0)
					{
						waitMs += RandomMs(pace.PauseFrom, pace.PauseTo);
						MacLog.Write("run", "break after " + handled + " recipients");
					}
					await WaitAsync(waitMs);
				}
				Finish();
			}
			finally
			{
				session.Changed -= onSession;
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("run", ex);
			Problem = ex.Message;
			Finish();
		}
	}

	private void Finish()
	{
		Current = null;
		bool stopped = stopRequested;
		foreach (RunTarget target in Run.Targets.Where(t => t.State != RunTarget.Done))
		{
			if (target.State == RunTarget.Sending)
			{
				target.Outcome = "skipped";
				target.Reason = "Interrupted";
			}
			else
			{
				target.Outcome = "failed";
				target.Reason = stopped ? "Stopped" : "NotReached";
			}
			target.State = RunTarget.Done;
		}
		Run.FinishedAt = DateTime.UtcNow;
		active.Stop();
		Run.State = stopped ? "stopped" : "finished";
		Save();
		MacLog.Write("run", "run " + Run.State + ": " + Run.Count("sent") + " sent, " + Run.Count("failed") + " failed, " + Run.Count("skipped") + " skipped");
		Raise();
	}

	/// <summary>Waits until WhatsApp is ready (QR scan when needed). False when the run was stopped meanwhile.</summary>
	private async Task<bool> WaitForWhatsAppAsync()
	{
		if (!session.IsReady)
		{
			SetState("waiting");
		}
		while (!session.IsReady)
		{
			if (stopRequested)
			{
				return false;
			}
			if (session.Stage == WaSession.Failed)
			{
				Problem = session.ErrorCode == "chrome"
					? Text("Google Chrome could not be opened for WhatsApp Web. Install Google Chrome, then press Show WhatsApp to try again.", "تعذّر فتح Google Chrome لواتساب ويب. ثبّت Google Chrome ثم اضغط «إظهار واتساب» للمحاولة مرة أخرى.")
					: Text("WhatsApp Web could not be opened. Press Show WhatsApp to try again.", "تعذّر فتح واتساب ويب. اضغط «إظهار واتساب» للمحاولة مرة أخرى.");
				Raise();
			}
			await Task.Delay(300);
		}
		Problem = "";
		SetState(pauseRequested ? "paused" : "running");
		return true;
	}

	/// <summary>Before each recipient: honours Pause and Stop, and waits for WhatsApp after a sign-out. False = stop.</summary>
	private async Task<bool> CheckpointAsync()
	{
		while (true)
		{
			if (stopRequested)
			{
				return false;
			}
			if (pauseRequested)
			{
				SetState("paused");
				await Task.Delay(200);
				continue;
			}
			if (!session.IsReady)
			{
				MacLog.Write("run", "WhatsApp not ready in the middle of the run; waiting");
				if (!await WaitForWhatsAppAsync())
				{
					return false;
				}
				continue;
			}
			SetState("running");
			return true;
		}
	}

	private async Task WaitAsync(int milliseconds)
	{
		int left = milliseconds;
		while (left > 0 && !stopRequested)
		{
			if (pauseRequested)
			{
				SetState("paused");
				await Task.Delay(200);
				continue;
			}
			if (Run.State == "paused")
			{
				SetState("running");
			}
			int step = Math.Min(200, left);
			await Task.Delay(step);
			left -= step;
		}
	}

	private async Task SendOneAsync(RunTarget target)
	{
		Current = target;
		target.State = RunTarget.Sending;
		string text = MessageVariables.Fill(Run.Message, string.IsNullOrWhiteSpace(target.Name) ? null : target.Name, target.Target, null, MessageSpin.SeedFor(Run.Id, target.Target));
		target.Text = text;
		Save();
		Raise();
		WaJsResult.Send result = await session.Page.SendTextAsync(target.Target, text, linkPreview);
		if (result.State == WaJsResult.SendState.FailedBeforeSend && !stopRequested)
		{
			// Nothing reached WhatsApp: once more when the page is ready again.
			MacLog.Write("run", "send did not start (" + result.Why + "), trying once more");
			await Task.Delay(2500);
			if (!stopRequested && (session.IsReady || await WaitReadyShortAsync()))
			{
				result = await session.Page.SendTextAsync(target.Target, text, linkPreview);
			}
		}
		DateTime now = DateTime.UtcNow;
		switch (result.State)
		{
		case WaJsResult.SendState.Sent:
			target.Outcome = "sent";
			target.Reason = "Success";
			target.MessageKey = string.IsNullOrEmpty(result.Key) ? WaJsResult.KeyOf(result.MessageId) : result.Key;
			target.Ack = result.Ack;
			SentHistory.Shared.Record(target.Target, now);
			break;
		case WaJsResult.SendState.NotOnWhatsApp:
			target.Outcome = "failed";
			target.Reason = "ContactNotFound";
			break;
		case WaJsResult.SendState.FailedBeforeSend:
			target.Outcome = "failed";
			target.Reason = "NotSent";
			break;
		default:
			// The send started and was not confirmed: it may have gone out, so it is never sent again.
			target.Outcome = "failed";
			target.Reason = "Failed";
			break;
		}
		target.State = RunTarget.Done;
		target.At = now;
		Save();
		Raise();
	}

	private async Task<bool> WaitReadyShortAsync()
	{
		using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
		return await session.WaitReadyAsync(cts.Token);
	}

	private int RandomMs(int fromSeconds, int toSeconds)
	{
		int from = Math.Max(0, fromSeconds) * 1000;
		int to = Math.Max(from, Math.Max(0, toSeconds) * 1000);
		lock (random)
		{
			return random.Next(from, to + 1);
		}
	}

	/// <summary>Applies delivered / read ticks to this run's recipients. True when something changed.</summary>
	public bool ApplyAcks(List<KeyValuePair<string, int>> acks)
	{
		bool changed = false;
		Dictionary<string, RunTarget> byKey = Run.Targets.Where(t => !string.IsNullOrEmpty(t.MessageKey)).GroupBy(t => t.MessageKey).ToDictionary(g => g.Key, g => g.First());
		foreach (KeyValuePair<string, int> ack in acks)
		{
			if (byKey.TryGetValue(ack.Key, out RunTarget target) && (target.Ack ?? 0) < ack.Value)
			{
				target.Ack = ack.Value;
				changed = true;
			}
		}
		if (changed)
		{
			Save();
			Raise();
		}
		return changed;
	}

	internal static Func<bool> ArabicText = () => MacSettings.Current.Arabic;

	private static string Text(string en, string ar)
	{
		return ArabicText() ? ar : en;
	}
}
