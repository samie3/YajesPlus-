using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace YajesPlus;

/// <summary>
/// 1.0.27: notes work that holds the window's (UI) thread, so a freeze ("Yajes Plus is not responding") leaves a trace
/// the owner can send. Two cheap parts:
///   * <see cref="Track"/>: a Stopwatch around a named piece of UI-thread work (every Web UI bridge command, the contacts
///     store timers). Anything that takes longer than 500 ms is written to logs\ui-stalls.log with its name.
///   * <see cref="Start"/>: a background thread posts a heartbeat to the window every 250 ms. When the heartbeat has not
///     come back for 2 s the log gets "window not responding" with the name of the work that is running, and the total
///     when it comes back.
/// Never throws; the log is capped at 1 MB (one old copy kept).
/// </summary>
public static class UiWatchdog
{
	public const int SlowMs = 500;

	public const int StallMs = 2000;

	private static readonly object logLock = new object();

	private static readonly Stopwatch clock = Stopwatch.StartNew();

	private static volatile string current = "";

	private static long currentSince;

	private static long lastBeat;

	private static Thread monitor;

	/// <summary>Name of the UI-thread work running now ("" when none is tracked). Read by the CI freeze test.</summary>
	public static string Current => current;

	/// <summary>Longest tracked UI-thread work this session (ms) and its name. Read by the CI freeze test.</summary>
	public static long LongestMs { get; private set; }

	public static string LongestName { get; private set; } = "";

	public static string LogFile => Path.Combine(AppPaths.LogsFolder, "ui-stalls.log");

	public struct Scope : IDisposable
	{
		private readonly string name;

		private readonly string previous;

		private readonly long previousSince;

		private readonly long started;

		internal Scope(string name)
		{
			this.name = name ?? "";
			previous = current;
			previousSince = Interlocked.Read(ref currentSince);
			started = clock.ElapsedMilliseconds;
			current = this.name;
			Interlocked.Exchange(ref currentSince, started);
		}

		public void Dispose()
		{
			if (name == null)
			{
				return;
			}
			long took = clock.ElapsedMilliseconds - started;
			current = previous ?? "";
			Interlocked.Exchange(ref currentSince, previousSince);
			if (took > LongestMs)
			{
				LongestMs = took;
				LongestName = name;
			}
			if (took >= SlowMs)
			{
				Write("slow " + took.ToString(CultureInfo.InvariantCulture) + " ms on the window thread: " + name);
			}
		}
	}

	/// <summary>using (UiWatchdog.Track("bridge:contacts-view.rows")) { ... }</summary>
	public static Scope Track(string name)
	{
		return new Scope(name);
	}

	/// <summary>Starts the heartbeat for the main window (once).</summary>
	public static void Start(Control window)
	{
		if (window == null || monitor != null)
		{
			return;
		}
		Interlocked.Exchange(ref lastBeat, clock.ElapsedMilliseconds);
		monitor = new Thread(() => Loop(window)) { IsBackground = true, Name = "Yajes UI watchdog", Priority = ThreadPriority.BelowNormal };
		monitor.Start();
	}

	private static void Loop(Control window)
	{
		bool stalled = false;
		long stallStart = 0;
		string stallName = "";
		while (true)
		{
			Thread.Sleep(250);
			try
			{
				if (window.IsDisposed)
				{
					return;
				}
				if (!window.IsHandleCreated)
				{
					continue;
				}
				window.BeginInvoke((MethodInvoker)delegate { Interlocked.Exchange(ref lastBeat, clock.ElapsedMilliseconds); });
			}
			catch (Exception)
			{
				// The window is closing.
				return;
			}
			long now = clock.ElapsedMilliseconds;
			long silent = now - Interlocked.Read(ref lastBeat);
			if (!stalled && silent >= StallMs)
			{
				stalled = true;
				stallStart = now - silent;
				stallName = current;
				long since = now - Interlocked.Read(ref currentSince);
				Write("window not responding for " + silent.ToString(CultureInfo.InvariantCulture) + " ms; running: " + (stallName.Length > 0 ? stallName + " (for " + since.ToString(CultureInfo.InvariantCulture) + " ms)" : "(untracked work)"));
			}
			else if (stalled && silent < 500)
			{
				stalled = false;
				Write("window responding again after " + (now - stallStart).ToString(CultureInfo.InvariantCulture) + " ms" + (stallName.Length > 0 ? " (" + stallName + ")" : ""));
			}
		}
	}

	public static void Write(string line)
	{
		try
		{
			lock (logLock)
			{
				string path = LogFile;
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				FileInfo info = new FileInfo(path);
				if (info.Exists && info.Length > 1024 * 1024)
				{
					File.Copy(path, path + ".old", overwrite: true);
					File.Delete(path);
				}
				File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + line + Environment.NewLine, new UTF8Encoding(false));
			}
		}
		catch (Exception)
		{
			// Logging must never be the reason something fails.
		}
	}
}
