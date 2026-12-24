using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Sending;

/// <summary>One WhatsApp account a run sends from.</summary>
internal sealed class RunSender
{
	public string Id = "";

	public string Name = "";

	public WaSession Session;
}

/// <summary>
/// Sends one run, one recipient at a time, at the chosen pace: waits for WhatsApp (QR scan when needed), then for each
/// recipient fills the message ([NAME], spintax: MessageVariables.Fill, the Windows function), sends it through the
/// bridge (which checks the number first), records the outcome and waits the pace's random gap, with the longer break
/// every N recipients. Pause / Resume / Stop take effect within a fraction of a second, also during a wait. Signed out
/// in the middle: the run waits for WhatsApp again. Every step is saved, so a crash never sends a message twice.
/// 1.0.25: a run can send from several accounts. Who sends to whom is the Windows rotation (AccountRotation.cs, linked):
/// blocks of "switch every" recipients per account; when the planned account is signed out the recipient goes to the next
/// ready one (reroute), so one number dropping out never stalls the campaign. The run waits only when no account can send.
/// </summary>
internal sealed class CampaignRunner
{
	private readonly List<RunSender> senders;

	private readonly Dictionary<string, RotationAccount> rotation = new Dictionary<string, RotationAccount>(StringComparer.Ordinal);

	private List<string> plan = new List<string>();

	/// <summary>Called after every confirmed send with the account id (the per-number "sent today" count).</summary>
	public Action<string> SentFrom;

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
		: this(run, new List<RunSender> { new RunSender { Id = "", Name = "", Session = session } }, pace, linkPreview)
	{
	}

	public CampaignRunner(CampaignRun run, IList<RunSender> senders, SendingPace pace, bool linkPreview)
	{
		Run = run;
		this.senders = (senders ?? new List<RunSender>()).Where(s => s?.Session != null).ToList();
		if (this.senders.Count == 0)
		{
			throw new InvalidOperationException("A run needs a WhatsApp account to send from.");
		}
		foreach (RunSender sender in this.senders)
		{
			rotation[sender.Id] = new RotationAccount { Id = sender.Id, Name = sender.Name };
		}
		foreach (RunTarget done in run.Targets.Where(t => t.State == RunTarget.Done && t.Outcome == "sent"))
		{
			if (done.Sender != null && rotation.TryGetValue(done.Sender, out RotationAccount used))
			{
				used.Used++;
			}
		}
		this.pace = pace;
		this.linkPreview = linkPreview;
		activeBefore = run.ActiveSeconds;
	}

	public double ActiveSeconds => activeBefore + active.Elapsed.TotalSeconds;

	public bool StopRequested => stopRequested;

	public IReadOnlyList<RunSender> Senders => senders;

	/// <summary>True when at least one of the run's accounts is signed in and ready.</summary>
	private bool AnyReady => senders.Any(s => s.Session.IsReady);

	/// <summary>The account whose state the run card shows: a ready one, else the first.</summary>
	public WaSession ShownSession => senders.Select(s => s.Session).FirstOrDefault(s => s.IsReady) ?? senders[0].Session;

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
			Action onSession = Raise;
			foreach (RunSender sender in senders)
			{
				sender.Session.Start();
				sender.Session.Changed += onSession;
			}
			plan = AccountRotation.Plan(senders.Select(s => s.Id).ToList(), Run.Targets.Count, Run.SwitchEvery);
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
				foreach (RunSender sender in senders)
				{
					sender.Session.Changed -= onSession;
				}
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
		if (!AnyReady)
		{
			SetState("waiting");
		}
		while (!AnyReady)
		{
			if (stopRequested)
			{
				return false;
			}
			WaSession session = senders[0].Session;
			if (senders.All(s => s.Session.Stage == WaSession.Failed))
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
			if (!AnyReady)
			{
				MacLog.Write("run", "no account ready in the middle of the run; waiting");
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

	/// <summary>The account that sends to this recipient now (planned one, or the next ready one). Null = none ready.</summary>
	private RunSender PickSender(RunTarget target)
	{
		foreach (RunSender sender in senders)
		{
			rotation[sender.Id].Ready = sender.Session.IsReady;
		}
		string planned = target.Index >= 0 && target.Index < plan.Count ? plan[target.Index] : senders[0].Id;
		RotationAccount pick = AccountRotation.Pick(senders.Select(s => rotation[s.Id]).ToList(), planned);
		if (pick == null)
		{
			return null;
		}
		if (pick.Id != planned && senders.Count > 1)
		{
			MacLog.Write("run", "recipient " + target.Index + " rerouted from account " + planned + " to " + pick.Id + " (not ready)");
		}
		return senders.First(s => s.Id == pick.Id);
	}

	private async Task SendOneAsync(RunTarget target)
	{
		RunSender sender = PickSender(target);
		while (sender == null && !stopRequested)
		{
			if (!await WaitForWhatsAppAsync())
			{
				return;
			}
			sender = PickSender(target);
		}
		if (sender == null)
		{
			return;
		}
		WaSession session = sender.Session;
		Current = target;
		target.State = RunTarget.Sending;
		target.Sender = sender.Id;
		target.SenderName = sender.Name;
		string text = MessageVariables.Fill(Run.MessageFor(target), string.IsNullOrWhiteSpace(target.Name) ? null : target.Name, target.Target, null, MessageSpin.SeedFor(Run.Id, target.Target));
		target.Text = text;
		Save();
		Raise();
		WaJsResult.Send result = await session.Page.SendTextAsync(target.Target, text, linkPreview);
		if (result.State == WaJsResult.SendState.FailedBeforeSend && !stopRequested)
		{
			// Nothing reached WhatsApp: once more when the page is ready again.
			MacLog.Write("run", "send did not start (" + result.Why + "), trying once more");
			await Task.Delay(2500);
			if (!stopRequested && (session.IsReady || await WaitReadyShortAsync(session)))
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
			AccountRotation.Sent(rotation[sender.Id]);
			try
			{
				SentFrom?.Invoke(sender.Id);
			}
			catch (Exception ex)
			{
				MacLog.Error("run.ledger", ex);
			}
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

	private static async Task<bool> WaitReadyShortAsync(WaSession session)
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
