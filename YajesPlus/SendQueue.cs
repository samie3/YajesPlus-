using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;

namespace YajesPlus;

/// <summary>
/// Crash-safe record of every campaign send, kept on this PC only: %LocalAppData%\YajesPlus\send-queue.db (SQLite).
///
/// A campaign is written with all its recipients before the first message. For each recipient the state is written and
/// committed BEFORE the message goes out ("sending", attempts + 1) and again after ("sent", "failed" or "skipped").
/// After a crash, a power loss or a restart the campaign is still "active" in the queue and the app offers to resume it:
///   - "pending" recipients are sent as normal;
///   - "sent", "failed" and "skipped" recipients are never touched again;
///   - a recipient left in "sending" may or may not have received the message (the app stopped in the middle of that
///     one send), so it is marked "interrupted" and NOT sent again. That is the only way to promise no duplicates.
///
/// Plain ADO.NET over System.Data.SQLite (already shipped with the app): no service, no background thread, no extra
/// process. WAL journal with synchronous=FULL, so a committed state survives a power loss.
///
/// 1.0.19: the "acks" table keeps, per message sent through wa-js, the highest tick WhatsApp reported (1 sent,
/// 2 delivered, 3 read), keyed by the message id. Read-only bookkeeping: it never decides whether a recipient was sent.
/// </summary>
internal sealed class SendQueue
{
	public const string Pending = "pending";
	public const string Sending = "sending";
	public const string Sent = "sent";
	public const string Failed = "failed";
	public const string Skipped = "skipped";
	public const string Interrupted = "interrupted";

	public const string CampaignActive = "active";
	public const string CampaignFinished = "finished";
	public const string CampaignStopped = "stopped";
	public const string CampaignDiscarded = "discarded";

	private readonly string path;

	public static string DefaultPath => AppPaths.SendQueueFile;

	private static SendQueue shared;

	public static SendQueue Shared => shared ??= new SendQueue(DefaultPath);

	public SendQueue(string databasePath)
	{
		path = databasePath;
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
		using SQLiteConnection connection = Open();
		Execute(connection, null, @"
CREATE TABLE IF NOT EXISTS campaigns (
  id TEXT PRIMARY KEY,
  kind TEXT NOT NULL,
  name TEXT NOT NULL DEFAULT '',
  state TEXT NOT NULL,
  model TEXT NOT NULL DEFAULT '',
  total INTEGER NOT NULL DEFAULT 0,
  created_at TEXT NOT NULL,
  updated_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS items (
  campaign_id TEXT NOT NULL,
  idx INTEGER NOT NULL,
  target TEXT NOT NULL,
  name TEXT NOT NULL DEFAULT '',
  state TEXT NOT NULL,
  attempts INTEGER NOT NULL DEFAULT 0,
  reason TEXT NOT NULL DEFAULT '',
  texts TEXT NOT NULL DEFAULT '',
  updated_at TEXT NOT NULL,
  sent_at TEXT,
  PRIMARY KEY (campaign_id, idx)
);
CREATE INDEX IF NOT EXISTS items_state ON items (campaign_id, state);
CREATE TABLE IF NOT EXISTS acks (
  msg_key TEXT PRIMARY KEY,
  campaign_id TEXT NOT NULL,
  target TEXT NOT NULL DEFAULT '',
  ack INTEGER NOT NULL DEFAULT 1,
  sent_at TEXT NOT NULL,
  delivered_at TEXT,
  read_at TEXT
);
CREATE INDEX IF NOT EXISTS acks_campaign ON acks (campaign_id, target);");
		Upgrade(connection);
	}

	/// <summary>1.0.23 columns: campaigns.paused (Pause survives a restart) and items.account (which WhatsApp account
	/// sent it). Added with ALTER TABLE ... ADD COLUMN, which older versions ignore (they never select them), after a
	/// one-time backup copy of the queue (send-queue.db.before-1.0.23.bak). Idempotent.</summary>
	private void Upgrade(SQLiteConnection connection)
	{
		bool campaignsPaused = HasColumn(connection, "campaigns", "paused");
		bool itemsAccount = HasColumn(connection, "items", "account");
		if (campaignsPaused && itemsAccount)
		{
			return;
		}
		BackupOnce(connection, ".before-1.0.23.bak");
		if (!campaignsPaused)
		{
			Execute(connection, null, "ALTER TABLE campaigns ADD COLUMN paused INTEGER NOT NULL DEFAULT 0");
		}
		if (!itemsAccount)
		{
			Execute(connection, null, "ALTER TABLE items ADD COLUMN account TEXT NOT NULL DEFAULT ''");
		}
	}

	internal static bool HasColumn(SQLiteConnection connection, string table, string column)
	{
		using SQLiteCommand command = new SQLiteCommand("PRAGMA table_info(" + table + ")", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			if (string.Equals(Convert.ToString(reader["name"]), column, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A consistent copy of the whole queue (SQLite online backup, includes the WAL) next to it, kept once.</summary>
	private void BackupOnce(SQLiteConnection connection, string suffix)
	{
		string backup = path + suffix;
		if (File.Exists(backup))
		{
			return;
		}
		try
		{
			using SQLiteConnection target = new SQLiteConnection("Data Source=" + backup + ";Version=3;Pooling=False;");
			target.Open();
			connection.BackupDatabase(target, "main", "main", -1, null, 0);
		}
		catch (Exception)
		{
			// The backup is a convenience; the upgrade itself only adds columns with defaults.
			try
			{
				File.Delete(backup);
			}
			catch (Exception)
			{
			}
		}
	}

	/// <summary>1.0.23: remembers that the user paused this campaign (shown as paused after a restart; it is never
	/// resumed without the user).</summary>
	public void SetPaused(string campaignId, bool paused)
	{
		using SQLiteConnection connection = Open();
		Execute(connection, null, "UPDATE campaigns SET paused = @p1, updated_at = @p2 WHERE id = @p0", campaignId, paused ? 1 : 0, Now());
	}

	public bool IsPaused(string campaignId)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT paused FROM campaigns WHERE id = @p0", connection);
		command.Parameters.AddWithValue("@p0", campaignId);
		object value = command.ExecuteScalar();
		return value != null && value != DBNull.Value && Convert.ToInt32(value) != 0;
	}

	/// <summary>Per sending account: sent / failed counts of a campaign (1.0.23 per-account tracking).</summary>
	public Dictionary<string, int[]> CountByAccount(string campaignId)
	{
		Dictionary<string, int[]> map = new Dictionary<string, int[]>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT account, SUM(CASE WHEN state = 'sent' THEN 1 ELSE 0 END), SUM(CASE WHEN state IN ('failed', 'interrupted') THEN 1 ELSE 0 END) FROM items WHERE campaign_id = @p0 AND account <> '' GROUP BY account", connection);
		command.Parameters.AddWithValue("@p0", campaignId);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			map[reader.GetString(0)] = new[] { reader.IsDBNull(1) ? 0 : reader.GetInt32(1), reader.IsDBNull(2) ? 0 : reader.GetInt32(2) };
		}
		return map;
	}

	/// <summary>1.0.23: per sending account of a campaign: sent, failed, delivered and read (ticks are kept per
	/// recipient under the run's own id, <paramref name="ackCampaignId"/>, which differs from the queue id after a
	/// resume). Pending recipients have no account yet (the sender is chosen at send time), so pending is per campaign.</summary>
	public Dictionary<string, AccountProgress> ProgressByAccount(string campaignId, string ackCampaignId)
	{
		Dictionary<string, AccountProgress> map = new Dictionary<string, AccountProgress>(StringComparer.Ordinal);
		Dictionary<string, int> ticks = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (string id in new[] { campaignId, ackCampaignId }.Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.Ordinal))
		{
			foreach (KeyValuePair<string, int> pair in AcksByTarget(id))
			{
				ticks[pair.Key] = ticks.TryGetValue(pair.Key, out int best) ? Math.Max(best, pair.Value) : pair.Value;
			}
		}
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT account, target, state FROM items WHERE campaign_id = @p0 AND account <> ''", connection);
		command.Parameters.AddWithValue("@p0", campaignId ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			string account = reader.GetString(0);
			if (!map.TryGetValue(account, out AccountProgress progress))
			{
				progress = new AccountProgress();
				map[account] = progress;
			}
			string state = reader.GetString(2);
			if (state == Sent)
			{
				progress.Sent++;
				if (ticks.TryGetValue(AckTarget(reader.GetString(1)), out int tick))
				{
					progress.Tracked++;
					if (tick >= 2)
					{
						progress.Delivered++;
					}
					if (tick >= 3)
					{
						progress.Read++;
					}
				}
			}
			else if (state == Failed || state == Interrupted)
			{
				progress.Failed++;
			}
		}
		return map;
	}

	public string DatabasePath => path;

	private SQLiteConnection Open()
	{
		SQLiteConnection connection = new SQLiteConnection("Data Source=" + path + ";Version=3;Pooling=False;");
		connection.Open();
		Execute(connection, null, "PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL; PRAGMA busy_timeout=5000;");
		return connection;
	}

	private static int Execute(SQLiteConnection connection, SQLiteTransaction transaction, string sql, params object[] args)
	{
		using SQLiteCommand command = new SQLiteCommand(sql, connection, transaction);
		for (int i = 0; i < args.Length; i++)
		{
			command.Parameters.AddWithValue("@p" + i, args[i] ?? DBNull.Value);
		}
		return command.ExecuteNonQuery();
	}

	private static string Now()
	{
		return DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Starts a campaign, or continues one that is already in the queue under this id (a resume). On a new campaign every
	/// recipient is written as "pending" in one transaction. On a resume every "sending" recipient becomes "interrupted".
	/// </summary>
	public SendJournal Begin(string campaignId, string kind, string name, string modelJson, IList<SendTarget> targets)
	{
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		bool exists;
		using (SQLiteCommand command = new SQLiteCommand("SELECT COUNT(*) FROM campaigns WHERE id = @p0", connection, transaction))
		{
			command.Parameters.AddWithValue("@p0", campaignId);
			exists = Convert.ToInt64(command.ExecuteScalar()) > 0;
		}
		string now = Now();
		if (!exists)
		{
			Execute(connection, transaction, "INSERT INTO campaigns (id, kind, name, state, model, total, created_at, updated_at) VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p6)",
				campaignId, kind ?? "", name ?? "", CampaignActive, modelJson ?? "", targets.Count, now);
			using SQLiteCommand insert = new SQLiteCommand("INSERT INTO items (campaign_id, idx, target, name, state, updated_at) VALUES (@c, @i, @t, @n, @s, @u)", connection, transaction);
			insert.Parameters.Add("@c", System.Data.DbType.String).Value = campaignId;
			SQLiteParameter index = insert.Parameters.Add("@i", System.Data.DbType.Int32);
			SQLiteParameter target = insert.Parameters.Add("@t", System.Data.DbType.String);
			SQLiteParameter label = insert.Parameters.Add("@n", System.Data.DbType.String);
			insert.Parameters.Add("@s", System.Data.DbType.String).Value = Pending;
			insert.Parameters.Add("@u", System.Data.DbType.String).Value = now;
			for (int i = 0; i < targets.Count; i++)
			{
				index.Value = i;
				target.Value = targets[i].Target ?? "";
				label.Value = targets[i].Name ?? "";
				insert.ExecuteNonQuery();
			}
		}
		else
		{
			Execute(connection, transaction, "UPDATE items SET state = @p1, reason = 'Interrupted', updated_at = @p2 WHERE campaign_id = @p0 AND state = @p3", campaignId, Interrupted, now, Sending);
			Execute(connection, transaction, "UPDATE campaigns SET state = @p1, updated_at = @p2 WHERE id = @p0", campaignId, CampaignActive, now);
		}
		transaction.Commit();
		return new SendJournal(this, campaignId, ReadItems(connection, campaignId));
	}

	private static Dictionary<int, SendItem> ReadItems(SQLiteConnection connection, string campaignId)
	{
		Dictionary<int, SendItem> items = new Dictionary<int, SendItem>();
		using SQLiteCommand command = new SQLiteCommand("SELECT idx, target, name, state, attempts, reason, texts FROM items WHERE campaign_id = @p0 ORDER BY idx", connection);
		command.Parameters.AddWithValue("@p0", campaignId);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			SendItem item = new SendItem
			{
				Index = reader.GetInt32(0),
				Target = reader.GetString(1),
				Name = reader.GetString(2),
				State = reader.GetString(3),
				Attempts = reader.GetInt32(4),
				Reason = reader.GetString(5),
				Texts = reader.GetString(6)
			};
			items[item.Index] = item;
		}
		return items;
	}

	/// <summary>Claims the recipient for sending. 1.0.23: idempotent: only a "pending" recipient is claimed (the key is
	/// campaign id + position), so the same recipient can never be dispatched twice, even when two paths (a resume, a
	/// reassignment to another account) reach it. Returns false when it was not pending.</summary>
	internal bool MarkSending(string campaignId, int index, string account = "")
	{
		using SQLiteConnection connection = Open();
		return Execute(connection, null, "UPDATE items SET state = @p2, attempts = attempts + 1, updated_at = @p3, account = @p4 WHERE campaign_id = @p0 AND idx = @p1 AND state = 'pending'", campaignId, index, Sending, Now(), account ?? "") == 1;
	}

	internal void MarkDone(string campaignId, int index, string state, string reason, string texts)
	{
		string now = Now();
		using SQLiteConnection connection = Open();
		Execute(connection, null, "UPDATE items SET state = @p2, reason = @p3, texts = @p4, updated_at = @p5, sent_at = CASE WHEN @p2 = 'sent' THEN @p5 ELSE sent_at END WHERE campaign_id = @p0 AND idx = @p1",
			campaignId, index, state, reason ?? "", texts ?? "", now);
		Execute(connection, null, "UPDATE campaigns SET updated_at = @p1 WHERE id = @p0", campaignId, now);
	}

	public void SetCampaignState(string campaignId, string state)
	{
		using SQLiteConnection connection = Open();
		Execute(connection, null, "UPDATE campaigns SET state = @p1, updated_at = @p2 WHERE id = @p0", campaignId, state, Now());
	}

	/// <summary>Campaigns that were still running when the app stopped (crash, power loss, restart), newest first.
	/// The campaign running right now in this app is left out.</summary>
	public List<SendQueueCampaign> ListInterrupted(string runningId)
	{
		List<SendQueueCampaign> list = new List<SendQueueCampaign>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand(@"SELECT c.id, c.kind, c.name, c.total, c.created_at, c.updated_at,
  SUM(CASE WHEN i.state = 'sent' THEN 1 ELSE 0 END),
  SUM(CASE WHEN i.state = 'pending' THEN 1 ELSE 0 END),
  SUM(CASE WHEN i.state IN ('sending', 'interrupted') THEN 1 ELSE 0 END),
  SUM(CASE WHEN i.state IN ('failed', 'skipped') THEN 1 ELSE 0 END),
  MAX(c.paused)
FROM campaigns c LEFT JOIN items i ON i.campaign_id = c.id
WHERE c.state = 'active' AND c.id <> @p0
GROUP BY c.id ORDER BY c.updated_at DESC", connection);
		command.Parameters.AddWithValue("@p0", runningId ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new SendQueueCampaign
			{
				Id = reader.GetString(0),
				Kind = reader.GetString(1),
				Name = reader.GetString(2),
				Total = reader.GetInt32(3),
				CreatedAt = reader.GetString(4),
				UpdatedAt = reader.GetString(5),
				Sent = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
				Pending = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
				Interrupted = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
				Other = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
				Paused = !reader.IsDBNull(10) && reader.GetInt32(10) != 0
			});
		}
		return list;
	}

	public string ReadModel(string campaignId)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT model FROM campaigns WHERE id = @p0", connection);
		command.Parameters.AddWithValue("@p0", campaignId);
		return command.ExecuteScalar() as string;
	}

	public string ReadKind(string campaignId)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT kind FROM campaigns WHERE id = @p0", connection);
		command.Parameters.AddWithValue("@p0", campaignId);
		return command.ExecuteScalar() as string;
	}

	// ----- Delivered / read ticks (1.0.19) ------------------------------------------------------------------------

	/// <summary>Only the digits of a number, so "+966 50..." and "96650..." are one recipient.</summary>
	public static string AckTarget(string target)
	{
		if (string.IsNullOrEmpty(target))
		{
			return "";
		}
		if (target.IndexOf('@') >= 0)
		{
			return target.Trim();
		}
		System.Text.StringBuilder digits = new System.Text.StringBuilder(target.Length);
		foreach (char c in target)
		{
			if (c >= '0' && c <= '9')
			{
				digits.Append(c);
			}
		}
		return digits.ToString();
	}

	/// <summary>Remembers one message sent to a campaign recipient (ack as WhatsApp gave it with the send, usually 1).</summary>
	public void RecordMessage(string campaignId, string target, string messageKey, int ack)
	{
		if (string.IsNullOrEmpty(campaignId) || string.IsNullOrEmpty(messageKey))
		{
			return;
		}
		string now = Now();
		using SQLiteConnection connection = Open();
		Execute(connection, null, "INSERT OR IGNORE INTO acks (msg_key, campaign_id, target, ack, sent_at) VALUES (@p0, @p1, @p2, 1, @p3)", messageKey, campaignId, AckTarget(target), now);
		if (ack >= 2)
		{
			ApplyAck(connection, null, messageKey, ack, now);
		}
	}

	private static int ApplyAck(SQLiteConnection connection, SQLiteTransaction transaction, string key, int ack, string now)
	{
		return Execute(connection, transaction, @"UPDATE acks SET ack = @p1,
  delivered_at = CASE WHEN @p1 >= 2 THEN COALESCE(delivered_at, @p2) ELSE delivered_at END,
  read_at = CASE WHEN @p1 >= 3 THEN COALESCE(read_at, @p2) ELSE read_at END
WHERE msg_key = @p0 AND ack < @p1", key, ack, now);
	}

	/// <summary>Applies the ticks WhatsApp reported. A tick never goes down; unknown message ids are ignored.
	/// Returns how many messages changed.</summary>
	public int ApplyAcks(IEnumerable<KeyValuePair<string, int>> acks)
	{
		int changed = 0;
		string now = Now();
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		foreach (KeyValuePair<string, int> pair in acks)
		{
			if (!string.IsNullOrEmpty(pair.Key) && pair.Value >= 2)
			{
				changed += ApplyAck(connection, transaction, pair.Key, Math.Min(pair.Value, 4), now);
			}
		}
		transaction.Commit();
		return changed;
	}

	/// <summary>Recipients of a campaign with a message tracked, delivered (2+) and read (3+).</summary>
	public AckCounts CountAcks(string campaignId)
	{
		Dictionary<string, AckCounts> all = CountAcksFor(campaignId);
		return all.TryGetValue(campaignId ?? "", out AckCounts counts) ? counts : new AckCounts();
	}

	/// <summary>Counts for every campaign (null) or one campaign, keyed by campaign id.</summary>
	public Dictionary<string, AckCounts> CountAcksFor(string campaignId)
	{
		Dictionary<string, AckCounts> result = new Dictionary<string, AckCounts>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand(@"SELECT campaign_id, COUNT(*), SUM(CASE WHEN best >= 2 THEN 1 ELSE 0 END), SUM(CASE WHEN best >= 3 THEN 1 ELSE 0 END)
FROM (SELECT campaign_id, target, MAX(ack) AS best FROM acks" + (campaignId == null ? "" : " WHERE campaign_id = @p0") + @" GROUP BY campaign_id, target)
GROUP BY campaign_id", connection);
		if (campaignId != null)
		{
			command.Parameters.AddWithValue("@p0", campaignId);
		}
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			result[reader.GetString(0)] = new AckCounts
			{
				Tracked = reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader.GetValue(1)),
				Delivered = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
				Read = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3))
			};
		}
		return result;
	}

	/// <summary>Highest tick per recipient (digits only, see <see cref="AckTarget"/>) of one campaign.</summary>
	public Dictionary<string, int> AcksByTarget(string campaignId)
	{
		Dictionary<string, int> result = new Dictionary<string, int>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT target, MAX(ack) FROM acks WHERE campaign_id = @p0 GROUP BY target", connection);
		command.Parameters.AddWithValue("@p0", campaignId ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			result[reader.GetString(0)] = Convert.ToInt32(reader.GetValue(1));
		}
		return result;
	}

	/// <summary>Finished, stopped and discarded campaigns older than this are removed (the results are kept in the app's
	/// campaign results; this queue only exists to resume).</summary>
	public void Prune(TimeSpan keep)
	{
		string cutoff = DateTime.Now.Subtract(keep).ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		Execute(connection, transaction, "DELETE FROM items WHERE campaign_id IN (SELECT id FROM campaigns WHERE state <> 'active' AND updated_at < @p0)", cutoff);
		Execute(connection, transaction, "DELETE FROM campaigns WHERE state <> 'active' AND updated_at < @p0", cutoff);
		// Ticks are kept longer than the resume data: campaign reports show them (at least 90 days).
		string ackCutoff = DateTime.Now.Subtract(keep > TimeSpan.FromDays(90) ? keep : TimeSpan.FromDays(90)).ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
		Execute(connection, transaction, "DELETE FROM acks WHERE sent_at < @p0", ackCutoff);
		transaction.Commit();
	}
}

/// <summary>1.0.23: one sending account's results in a campaign.</summary>
internal sealed class AccountProgress
{
	public int Sent;

	public int Failed;

	/// <summary>Sent recipients whose ticks are followed (wa-js sends); delivered / read count among these.</summary>
	public int Tracked;

	public int Delivered;

	public int Read;
}

internal sealed class AckCounts
{
	/// <summary>Recipients with at least one message whose ticks are followed.</summary>
	public int Tracked;

	public int Delivered;

	public int Read;
}

internal sealed class SendTarget
{
	public string Target;

	public string Name;

	public SendTarget(string target, string name)
	{
		Target = target;
		Name = name;
	}
}

internal sealed class SendItem
{
	public int Index;

	public string Target;

	public string Name;

	public string State;

	public int Attempts;

	public string Reason;

	public string Texts;
}

internal sealed class SendQueueCampaign
{
	public string Id;

	public string Kind;

	public string Name;

	public int Total;

	public int Sent;

	public int Pending;

	public int Interrupted;

	public int Other;

	public string CreatedAt;

	public string UpdatedAt;

	/// <summary>1.0.23: the user had paused it when the app stopped.</summary>
	public bool Paused;
}

/// <summary>One campaign's place in the queue, used by the sending loop: ask IsSettled before a recipient, call
/// BeforeSend right before the message goes out and After when the recipient is done.</summary>
internal sealed class SendJournal
{
	private readonly SendQueue queue;

	private readonly Dictionary<int, SendItem> items;

	public string CampaignId { get; }

	internal SendJournal(SendQueue queue, string campaignId, Dictionary<int, SendItem> items)
	{
		this.queue = queue;
		CampaignId = campaignId;
		this.items = items;
	}

	/// <summary>The recipient at this position as the queue last saw it (null when unknown).</summary>
	public SendItem Item(int index)
	{
		return items.TryGetValue(index, out SendItem item) ? item : null;
	}

	/// <summary>True when this recipient must not be sent to again: sent, failed, skipped or interrupted.</summary>
	public bool IsSettled(int index)
	{
		SendItem item = Item(index);
		return item != null && item.State != SendQueue.Pending;
	}

	/// <summary>Written and committed before the message goes out. False when the queue no longer had it pending
	/// (already claimed): the caller must not send.</summary>
	public bool BeforeSend(int index, string account = "")
	{
		bool claimed = queue.MarkSending(CampaignId, index, account);
		SendItem item = Item(index);
		if (item != null && claimed)
		{
			item.State = SendQueue.Sending;
			item.Attempts++;
		}
		return claimed;
	}

	public void After(int index, string state, string reason, string texts)
	{
		queue.MarkDone(CampaignId, index, state, reason, texts);
		SendItem item = Item(index);
		if (item != null)
		{
			item.State = state;
			item.Reason = reason ?? "";
			item.Texts = texts ?? "";
		}
	}

	public void Finish(bool stopped)
	{
		queue.SetCampaignState(CampaignId, stopped ? SendQueue.CampaignStopped : SendQueue.CampaignFinished);
	}
}
