using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using YajesPlus;

// Crash tests for the sending queue. The "worker" mode is a fake campaign: for each recipient it asks the queue, writes
// "sending", "delivers" the message by appending a line to delivered.log (standing in for WhatsApp), then writes the
// result. The tests kill the worker at chosen points (and at random), start it again with the same campaign id (resume)
// and check that no recipient got the message twice and that every recipient is accounted for.
internal static class Program
{
	private static int failures;

	private static readonly StringBuilder Report = new StringBuilder();

	private static int Main(string[] args)
	{
		if (args.Length > 0 && args[0] == "worker")
		{
			return Worker(args[1], args[2], args[3], int.Parse(args[4]), args.Length > 5 ? args[5] : "");
		}
		string root = Path.Combine(Path.GetTempPath(), "yajes-send-queue-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(root);
		try
		{
			CrashBeforeDelivery(root);
			CrashAfterDelivery(root);
			RandomKills(root);
			PausedCampaignSurvives(root);
			StoppedCampaignIsNotOffered(root);
			DeliveredAndReadTicks(root);
			GroupTicks(root);
		}
		catch (Exception ex)
		{
			Fail("unexpected: " + ex);
		}
		string summary = (failures == 0 ? "PASSED" : "FAILED (" + failures + ")") + "\n" + Report;
		Console.WriteLine(summary);
		string outFile = Environment.GetEnvironmentVariable("SEND_QUEUE_TEST_REPORT");
		if (!string.IsNullOrEmpty(outFile))
		{
			File.WriteAllText(outFile, summary);
		}
		try { Directory.Delete(root, true); } catch { }
		return failures == 0 ? 0 : 1;
	}

	// ----- the fake campaign -----

	private static int Worker(string db, string log, string id, int count, string crash)
	{
		// crash = "<index>:<mark|deliver>" kills this process right after that step for that recipient.
		int crashAt = -1;
		string crashPhase = "";
		if (crash.Contains(":"))
		{
			crashAt = int.Parse(crash.Split(':')[0]);
			crashPhase = crash.Split(':')[1];
		}
		SendQueue queue = new SendQueue(db);
		List<SendTarget> targets = Enumerable.Range(0, count).Select(i => new SendTarget("9665" + (10000000 + i), "Contact " + i)).ToList();
		SendJournal journal = queue.Begin(id, "contacts", "Test", "{\"model\":1}", targets);
		Random random = new Random();
		for (int i = 0; i < count; i++)
		{
			if (journal.IsSettled(i))
			{
				continue;
			}
			journal.BeforeSend(i);
			if (crashAt == i && crashPhase == "mark") HardKill();
			Deliver(log, targets[i].Target);
			if (crashAt == i && crashPhase == "deliver") HardKill();
			Thread.Sleep(random.Next(5, 25));
			journal.After(i, SendQueue.Sent, "Success", "Hello " + targets[i].Name);
		}
		journal.Finish(stopped: false);
		return 0;
	}

	private static void HardKill()
	{
		// No finally blocks, no flush: as close to a crash or power cut as a test can get.
		Process.GetCurrentProcess().Kill();
		Thread.Sleep(Timeout.Infinite);
	}

	private static void Deliver(string log, string target)
	{
		using FileStream stream = new FileStream(log, FileMode.Append, FileAccess.Write, FileShare.ReadWrite, 4096, FileOptions.WriteThrough);
		byte[] line = Encoding.UTF8.GetBytes(target + "\n");
		stream.Write(line, 0, line.Length);
		stream.Flush(true);
	}

	// ----- tests -----

	private static void CrashBeforeDelivery(string root)
	{
		Case("crash after 'sending' was written, before the message went out", root, 40, (db, log, id) =>
		{
			Expect(RunWorker(db, log, id, 40, "12:mark") != 0, "worker was killed");
			Expect(Interrupted(db).Any(c => c.Id == id), "campaign offered for resume after the crash");
			Expect(RunWorker(db, log, id, 40, "") == 0, "resume finished");
			Dictionary<string, int> sent = Delivered(log);
			Expect(sent.Values.All(n => n == 1), "no recipient got the message twice");
			Expect(sent.Count == 39, "39 of 40 delivered, got " + sent.Count);
			Expect(!sent.ContainsKey(Target(12)), "the interrupted recipient was not re-sent");
			Expect(State(db, id, 12) == SendQueue.Interrupted, "recipient 12 is marked interrupted");
			Expect(!Interrupted(db).Any(c => c.Id == id), "finished campaign no longer offered");
		});
	}

	private static void CrashAfterDelivery(string root)
	{
		Case("crash after the message went out, before 'sent' was written", root, 40, (db, log, id) =>
		{
			Expect(RunWorker(db, log, id, 40, "20:deliver") != 0, "worker was killed");
			Expect(RunWorker(db, log, id, 40, "") == 0, "resume finished");
			Dictionary<string, int> sent = Delivered(log);
			Expect(sent.Values.All(n => n == 1), "no recipient got the message twice (" + string.Join(",", sent.Where(p => p.Value > 1).Select(p => p.Key)) + ")");
			Expect(sent.Count == 40, "all 40 delivered exactly once, got " + sent.Count);
			Expect(State(db, id, 20) == SendQueue.Interrupted, "recipient 20 is marked interrupted (not re-sent)");
		});
	}

	private static void RandomKills(string root)
	{
		Case("killed three times at random moments, then resumed", root, 120, (db, log, id) =>
		{
			int kills = 0;
			foreach (int after in new[] { 25, 55, 90 })
			{
				Process worker = StartWorker(db, log, id, 120, "");
				Stopwatch wait = Stopwatch.StartNew();
				while (!worker.HasExited && LineCount(log) < after && wait.ElapsedMilliseconds < 60000)
				{
					Thread.Sleep(2);
				}
				if (!worker.HasExited)
				{
					worker.Kill();
					worker.WaitForExit();
					kills++;
				}
			}
			Expect(kills == 3, "worker killed 3 times, was " + kills);
			Expect(RunWorker(db, log, id, 120, "") == 0, "resume finished");
			Dictionary<string, int> sent = Delivered(log);
			int interrupted = Enumerable.Range(0, 120).Count(i => State(db, id, i) == SendQueue.Interrupted);
			int sentState = Enumerable.Range(0, 120).Count(i => State(db, id, i) == SendQueue.Sent);
			Expect(sent.Values.All(n => n == 1), "no recipient got the message twice (" + string.Join(",", sent.Where(p => p.Value > 1).Select(p => p.Key)) + ")");
			Expect(interrupted <= kills, "at most one interrupted recipient per kill, got " + interrupted);
			Expect(sentState + interrupted == 120, "every recipient is sent or interrupted (" + sentState + " + " + interrupted + ")");
			Expect(Enumerable.Range(0, 120).Where(i => State(db, id, i) == SendQueue.Sent).All(i => sent.ContainsKey(Target(i))), "every recipient marked sent was delivered");
			Report.AppendLine("    kills=" + kills + " delivered=" + sent.Count + " interrupted=" + interrupted);
		});
	}

	private static void PausedCampaignSurvives(string root)
	{
		Case("a campaign written to the queue and never finished is offered after a restart", root, 10, (db, log, id) =>
		{
			SendQueue queue = new SendQueue(db);
			SendJournal journal = queue.Begin(id, "contacts", "Paused", "{\"model\":2}", Enumerable.Range(0, 10).Select(i => new SendTarget(Target(i), "")).ToList());
			for (int i = 0; i < 4; i++)
			{
				journal.BeforeSend(i);
				journal.After(i, SendQueue.Sent, "Success", "x");
			}
			SendQueue reopened = new SendQueue(db);
			SendQueueCampaign found = reopened.ListInterrupted("").FirstOrDefault(c => c.Id == id);
			Expect(found != null && found.Sent == 4 && found.Pending == 6, "listed with 4 sent and 6 left");
			Expect(reopened.ListInterrupted(id).All(c => c.Id != id), "the campaign running now is not listed");
			Expect(reopened.ReadModel(id) == "{\"model\":2}", "campaign settings kept for the resume");
		});
	}

	private static void StoppedCampaignIsNotOffered(string root)
	{
		Case("a campaign the user stopped is not offered for resume", root, 5, (db, log, id) =>
		{
			SendQueue queue = new SendQueue(db);
			SendJournal journal = queue.Begin(id, "contacts", "Stopped", "{}", Enumerable.Range(0, 5).Select(i => new SendTarget(Target(i), "")).ToList());
			journal.Finish(stopped: true);
			Expect(!queue.ListInterrupted("").Any(c => c.Id == id), "not listed");
		});
	}

	// 1.0.19: delivered / read ticks are bookkeeping only; they never touch the items (sent / failed) of a campaign.
	private static void DeliveredAndReadTicks(string root)
	{
		Case("delivered and read ticks are counted per recipient and never go down", root, 4, (db, log, id) =>
		{
			SendQueue queue = new SendQueue(db);
			SendJournal journal = queue.Begin(id, "contacts", "Ticks", "{}", Enumerable.Range(0, 4).Select(i => new SendTarget(Target(i), "")).ToList());
			for (int i = 0; i < 4; i++)
			{
				journal.BeforeSend(i);
				journal.After(i, SendQueue.Sent, "Success", "hi");
			}
			queue.RecordMessage(id, "+966 50 000 0000", "K0a", 1);
			queue.RecordMessage(id, "966500000000", "K0b", 1);
			queue.RecordMessage(id, "966500000001", "K1", 1);
			queue.RecordMessage(id, "966500000002", "K2", 2);
			queue.RecordMessage(id, "966500000003", "", 1);
			queue.RecordMessage(id, "966500000001", "K1", 1);
			AckCounts start = queue.CountAcks(id);
			Expect(start.Tracked == 3 && start.Delivered == 1 && start.Read == 0, "tracked 3, delivered 1 at the start: " + start.Tracked + "/" + start.Delivered + "/" + start.Read);
			int changed = queue.ApplyAcks(new[]
			{
				new KeyValuePair<string, int>("K0a", 3),
				new KeyValuePair<string, int>("K1", 2),
				new KeyValuePair<string, int>("UNKNOWN", 3),
				new KeyValuePair<string, int>("K2", 1)
			});
			Expect(changed == 2, "two messages changed: " + changed);
			queue.ApplyAcks(new[] { new KeyValuePair<string, int>("K0a", 2) });
			AckCounts after = queue.CountAcks(id);
			Expect(after.Tracked == 3 && after.Delivered == 3 && after.Read == 1, "3 delivered, 1 read: " + after.Tracked + "/" + after.Delivered + "/" + after.Read);
			Dictionary<string, int> byTarget = queue.AcksByTarget(id);
			Expect(byTarget.TryGetValue("966500000000", out int best) && best == 3, "a read tick never goes back to delivered");
			Expect(queue.CountAcksFor(null).ContainsKey(id), "counts for all campaigns");
			Expect(!queue.ListInterrupted("").Any(c => c.Id == id) || queue.ListInterrupted("").First(c => c.Id == id).Sent == 4, "items unchanged by ticks");
			journal.Finish(stopped: false);
			queue.Prune(TimeSpan.FromDays(30));
			Expect(queue.CountAcks(id).Tracked == 3, "fresh ticks survive a prune");
			Expect(new SendQueue(db).CountAcks(id).Read == 1, "ticks survive a restart (database reopened)");
		});
	}

	private static void GroupTicks(string root)
	{
		Case("group campaign ticks are kept by group id (@g.us), never by the group name", root, 2, (db, log, id) =>
		{
			SendQueue queue = new SendQueue(db);
			const string groupA = "120363000000000001@g.us";
			const string groupB = "120363000000000002@g.us";
			Expect(SendQueue.AckTarget(" " + groupA + " ") == groupA, "AckTarget keeps a group id as it is: " + SendQueue.AckTarget(groupA));
			Expect(SendQueue.AckTarget("Family 2024") == "2024", "a group name is not a key (why rows carry the group id): " + SendQueue.AckTarget("Family 2024"));
			queue.RecordMessage(id, groupA, "G1", 1);
			queue.RecordMessage(id, groupB, "G2", 1);
			queue.ApplyAcks(new[] { new KeyValuePair<string, int>("G1", 3), new KeyValuePair<string, int>("G2", 2) });
			Dictionary<string, int> byTarget = queue.AcksByTarget(id);
			Expect(byTarget.TryGetValue(groupA, out int a) && a == 3 && byTarget.TryGetValue(groupB, out int b) && b == 2, "read in group A, delivered in group B");
			Expect(queue.CountAcks(id).Tracked == 2, "two group messages tracked");
		});
	}

	// ----- helpers -----

	private static void Case(string name, string root, int count, Action<string, string, string> body)
	{
		int before = failures;
		string dir = Path.Combine(root, Guid.NewGuid().ToString("N").Substring(0, 6));
		Directory.CreateDirectory(dir);
		Stopwatch clock = Stopwatch.StartNew();
		try
		{
			body(Path.Combine(dir, "send-queue.db"), Path.Combine(dir, "delivered.log"), "c-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		}
		catch (Exception ex)
		{
			Fail(ex.ToString());
		}
		Report.Insert(Report.Length, (failures == before ? "  ok   " : "  FAIL ") + name + " (" + clock.ElapsedMilliseconds + " ms)\n");
	}

	private static void Expect(bool condition, string what)
	{
		if (!condition)
		{
			Fail(what);
		}
	}

	private static void Fail(string what)
	{
		failures++;
		Report.AppendLine("    failed: " + what);
	}

	private static string Target(int i) => "9665" + (10000000 + i);

	private static Process StartWorker(string db, string log, string id, int count, string crash)
	{
		string self = Environment.ProcessPath;
		string dll = typeof(Program).Assembly.Location;
		ProcessStartInfo info = Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
			? new ProcessStartInfo(self, $"\"{dll}\" worker \"{db}\" \"{log}\" {id} {count} {crash}")
			: new ProcessStartInfo(self, $"worker \"{db}\" \"{log}\" {id} {count} {crash}");
		info.UseShellExecute = false;
		info.RedirectStandardOutput = true;
		info.RedirectStandardError = true;
		Process process = Process.Start(info);
		process.OutputDataReceived += (s, e) => { };
		process.ErrorDataReceived += (s, e) => { };
		process.BeginOutputReadLine();
		process.BeginErrorReadLine();
		return process;
	}

	private static int RunWorker(string db, string log, string id, int count, string crash)
	{
		Process process = StartWorker(db, log, id, count, crash);
		if (!process.WaitForExit(120000))
		{
			process.Kill();
			return -999;
		}
		return process.ExitCode;
	}

	private static Dictionary<string, int> Delivered(string log)
	{
		Dictionary<string, int> counts = new Dictionary<string, int>();
		if (!File.Exists(log)) return counts;
		foreach (string line in File.ReadAllLines(log).Where(l => l.Length > 0))
		{
			counts[line] = counts.TryGetValue(line, out int n) ? n + 1 : 1;
		}
		return counts;
	}

	private static int LineCount(string log)
	{
		try
		{
			using FileStream stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			int lines = 0;
			int b;
			while ((b = stream.ReadByte()) >= 0) if (b == '\n') lines++;
			return lines;
		}
		catch (IOException)
		{
			return 0;
		}
	}

	private static List<SendQueueCampaign> Interrupted(string db) => new SendQueue(db).ListInterrupted("");

	private static string State(string db, string id, int index)
	{
		using System.Data.SQLite.SQLiteConnection connection = new System.Data.SQLite.SQLiteConnection("Data Source=" + db + ";Version=3;Pooling=False;");
		connection.Open();
		using System.Data.SQLite.SQLiteCommand command = new System.Data.SQLite.SQLiteCommand("SELECT state FROM items WHERE campaign_id = @c AND idx = @i", connection);
		command.Parameters.AddWithValue("@c", id);
		command.Parameters.AddWithValue("@i", index);
		return command.ExecuteScalar() as string;
	}
}
