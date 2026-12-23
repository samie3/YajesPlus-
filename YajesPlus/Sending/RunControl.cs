using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace YajesPlus;

/// <summary>
/// 1.0.23: Pause / Resume / Stop for one campaign run that take effect at once, also in the middle of a wait (the
/// pause between messages, the pause after N messages, the number check). Before 1.0.23 the run only looked at its
/// flags between recipients, so a 5-minute batch pause ignored Stop for 5 minutes.
///
/// Every wait in a run goes through <see cref="WaitAsync"/> (UI thread) or <see cref="Wait"/> (worker thread): it
/// sleeps in short slices, stops counting while paused (the remaining time is kept, not restarted), and returns false as
/// soon as the run is stopped. An extra hold (the Safety Center's "Pause all sending") holds the run the same way as
/// Pause, without marking anyone as skipped. Pure logic, unit tested (tools/tests/campaign-engine).
/// </summary>
internal sealed class RunControl
{
	private volatile bool paused;

	private volatile bool stopped;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	/// <summary>Slice length in ms. Short enough that Pause/Stop feel instant, long enough to cost nothing.</summary>
	public int SliceMs = 200;

	/// <summary>Held from outside the run as well (Safety Center "Pause all sending"). Checked every slice.</summary>
	public Func<bool> ExternalHold;

	/// <summary>Stopped from outside (the run's own stop flag, the app closing). Checked every slice.</summary>
	public Func<bool> ExternalStop;

	private bool StopNow()
	{
		if (stopped)
		{
			return true;
		}
		try
		{
			return ExternalStop != null && ExternalStop();
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// <summary>Raised (on the waiting thread) when a wait starts or stops being held, with the reason ("paused",
	/// "safety"), or null when it continues.</summary>
	public event Action<string> HoldChanged;

	public bool IsPaused => paused;

	public bool IsStopped => stopped;

	public CancellationToken Token => stop.Token;

	public void Pause()
	{
		if (!stopped)
		{
			paused = true;
		}
	}

	public void Resume()
	{
		paused = false;
	}

	public void Stop()
	{
		stopped = true;
		paused = false;
		try
		{
			stop.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	/// <summary>Why the run is held right now: "paused", "safety", or null.</summary>
	public string HoldReason()
	{
		if (stopped)
		{
			return null;
		}
		if (paused)
		{
			return "paused";
		}
		bool external = false;
		try
		{
			external = ExternalHold != null && ExternalHold();
		}
		catch (Exception)
		{
		}
		return external ? "safety" : null;
	}

	/// <summary>Waits until the run is neither paused nor held. False when it was stopped.</summary>
	public Task<bool> HoldWhilePausedAsync()
	{
		return WaitAsync(0);
	}

	/// <summary>Waits <paramref name="ms"/> of running time (time while paused or held does not count). False as soon
	/// as the run is stopped.</summary>
	public async Task<bool> WaitAsync(int ms)
	{
		long remaining = Math.Max(0, ms);
		string announced = null;
		Stopwatch clock = Stopwatch.StartNew();
		while (true)
		{
			if (StopNow())
			{
				Announce(ref announced, null);
				return false;
			}
			string hold = HoldReason();
			if (hold != announced)
			{
				Announce(ref announced, hold);
			}
			long elapsed = clock.ElapsedMilliseconds;
			clock.Restart();
			if (hold == null)
			{
				remaining -= elapsed;
				if (remaining <= 0)
				{
					return !StopNow();
				}
			}
			int slice = (int)Math.Max(1, Math.Min(SliceMs, hold == null ? remaining : SliceMs));
			try
			{
				await Task.Delay(slice, stop.Token).ConfigureAwait(true);
			}
			catch (TaskCanceledException)
			{
				return false;
			}
			catch (ObjectDisposedException)
			{
				return false;
			}
		}
	}

	/// <summary>Blocking version for code that runs on a worker thread (old sending path). Same rules.</summary>
	public bool Wait(int ms)
	{
		long remaining = Math.Max(0, ms);
		string announced = null;
		Stopwatch clock = Stopwatch.StartNew();
		while (true)
		{
			if (StopNow())
			{
				Announce(ref announced, null);
				return false;
			}
			string hold = HoldReason();
			if (hold != announced)
			{
				Announce(ref announced, hold);
			}
			long elapsed = clock.ElapsedMilliseconds;
			clock.Restart();
			if (hold == null)
			{
				remaining -= elapsed;
				if (remaining <= 0)
				{
					return !StopNow();
				}
			}
			int slice = (int)Math.Max(1, Math.Min(SliceMs, hold == null ? remaining : SliceMs));
			if (stop.Token.WaitHandle.WaitOne(slice))
			{
				return false;
			}
		}
	}

	private void Announce(ref string announced, string hold)
	{
		if (announced == hold)
		{
			return;
		}
		announced = hold;
		try
		{
			HoldChanged?.Invoke(hold);
		}
		catch (Exception)
		{
		}
	}
}
