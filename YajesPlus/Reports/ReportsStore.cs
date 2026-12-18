using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using WASender;

namespace YajesPlus.Reports;

/// <summary>
/// Delivery-report tables in the app database (SysFiles\db.db). Every table is prefixed rpt_ and created by
/// <see cref="Migrate"/>, so the tables ProjectCommon.dll owns (Sessions, schedules) are never touched.
/// </summary>
internal sealed class ReportsStore
{
	/// <summary>Bump when a migration step is added below; rpt_schema remembers the last step applied.</summary>
	public const int SchemaVersion = 1;

	private static readonly string[] MigrationV1 =
	{
		@"CREATE TABLE IF NOT EXISTS rpt_runs (
	id TEXT PRIMARY KEY,
	source TEXT NOT NULL,
	campaign_id TEXT NOT NULL DEFAULT '',
	name TEXT NOT NULL DEFAULT '',
	kind TEXT NOT NULL DEFAULT 'numbers',
	message TEXT NOT NULL DEFAULT '',
	started_ts INTEGER NOT NULL DEFAULT 0,
	finished_ts INTEGER NOT NULL DEFAULT 0,
	retry_of TEXT NOT NULL DEFAULT ''
)",
		@"CREATE TABLE IF NOT EXISTS rpt_messages (
	id INTEGER PRIMARY KEY AUTOINCREMENT,
	run_id TEXT NOT NULL,
	target TEXT NOT NULL DEFAULT '',
	chat_id TEXT NOT NULL DEFAULT '',
	name TEXT NOT NULL DEFAULT '',
	is_group INTEGER NOT NULL DEFAULT 0,
	outcome TEXT NOT NULL DEFAULT 'sent',
	reason TEXT NOT NULL DEFAULT '',
	sent_ts INTEGER NOT NULL DEFAULT 0,
	delivered_ts INTEGER NOT NULL DEFAULT 0,
	read_ts INTEGER NOT NULL DEFAULT 0,
	replied_ts INTEGER NOT NULL DEFAULT 0,
	reply_text TEXT NOT NULL DEFAULT '',
	msg_id TEXT NOT NULL DEFAULT '',
	ack INTEGER,
	ack_state TEXT NOT NULL DEFAULT 'pending',
	tracking TEXT NOT NULL DEFAULT 'active',
	checks INTEGER NOT NULL DEFAULT 0,
	checked_ts INTEGER NOT NULL DEFAULT 0
)",
		"CREATE INDEX IF NOT EXISTS ix_rpt_messages_run ON rpt_messages (run_id)",
		"CREATE INDEX IF NOT EXISTS ix_rpt_messages_tracking ON rpt_messages (tracking, sent_ts)",
		"CREATE INDEX IF NOT EXISTS ix_rpt_messages_sent ON rpt_messages (sent_ts)",
		"CREATE INDEX IF NOT EXISTS ix_rpt_runs_campaign ON rpt_runs (campaign_id, started_ts)"
	};

	private static readonly object Gate = new object();

	private static bool migrated;

	private readonly string connectionString;

	public ReportsStore()
		: this(Path.Combine(Config.GetSysFolderPath(), SysFilesBootstrap.DatabaseFile))
	{
	}

	public ReportsStore(string databasePath)
	{
		// Default Timeout waits for ProjectCommon.dll or ScheduleChecker.exe if they hold the file for a moment.
		connectionString = "Data Source=" + databasePath + ";Version=3;Default Timeout=10;";
		lock (Gate)
		{
			if (!migrated)
			{
				Migrate();
				migrated = true;
			}
		}
	}

	private SQLiteConnection Open()
	{
		SQLiteConnection connection = new SQLiteConnection(connectionString);
		connection.Open();
		return connection;
	}

	private void Migrate()
	{
		using SQLiteConnection connection = Open();
		Execute(connection, "CREATE TABLE IF NOT EXISTS rpt_schema (version INTEGER NOT NULL)");
		long version;
		using (SQLiteCommand read = new SQLiteCommand("SELECT IFNULL(MAX(version), 0) FROM rpt_schema", connection))
		{
			version = Convert.ToInt64(read.ExecuteScalar() ?? 0L);
		}
		if (version >= SchemaVersion)
		{
			return;
		}
		using SQLiteTransaction transaction = connection.BeginTransaction();
		if (version < 1)
		{
			foreach (string sql in MigrationV1)
			{
				Execute(connection, sql, transaction);
			}
		}
		Execute(connection, "DELETE FROM rpt_schema", transaction);
		Execute(connection, "INSERT INTO rpt_schema (version) VALUES (" + SchemaVersion + ")", transaction);
		transaction.Commit();
	}

	private static void Execute(SQLiteConnection connection, string sql, SQLiteTransaction transaction = null)
	{
		using SQLiteCommand command = new SQLiteCommand(sql, connection, transaction);
		command.ExecuteNonQuery();
	}

	// ----- runs ----------------------------------------------------------------------------------

	public void InsertRun(ReportRun run)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand("INSERT OR REPLACE INTO rpt_runs (id, source, campaign_id, name, kind, message, started_ts, finished_ts, retry_of) VALUES (@id, @source, @campaign, @name, @kind, @message, @started, @finished, @retry)", connection);
			command.Parameters.AddWithValue("@id", run.Id);
			command.Parameters.AddWithValue("@source", run.Source ?? "");
			command.Parameters.AddWithValue("@campaign", run.CampaignId ?? "");
			command.Parameters.AddWithValue("@name", run.Name ?? "");
			command.Parameters.AddWithValue("@kind", run.Kind ?? "numbers");
			command.Parameters.AddWithValue("@message", run.Message ?? "");
			command.Parameters.AddWithValue("@started", run.StartedTs);
			command.Parameters.AddWithValue("@finished", run.FinishedTs);
			command.Parameters.AddWithValue("@retry", run.RetryOf ?? "");
			command.ExecuteNonQuery();
		}
	}

	public void FinishRun(string runId, long finishedTs)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand("UPDATE rpt_runs SET finished_ts = @ts WHERE id = @id", connection);
			command.Parameters.AddWithValue("@ts", finishedTs);
			command.Parameters.AddWithValue("@id", runId ?? "");
			command.ExecuteNonQuery();
		}
	}

	public ReportRun GetRun(string runId)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand("SELECT * FROM rpt_runs WHERE id = @id", connection);
			command.Parameters.AddWithValue("@id", runId ?? "");
			using SQLiteDataReader reader = command.ExecuteReader();
			return reader.Read() ? ReadRun(reader) : null;
		}
	}

	/// <summary>The newest unfinished run of a campaign, used to continue a paused Broadcast Studio run after a restart.</summary>
	public ReportRun LatestOpenRun(string source, string campaignId)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand("SELECT * FROM rpt_runs WHERE source = @source AND campaign_id = @campaign AND finished_ts = 0 ORDER BY started_ts DESC LIMIT 1", connection);
			command.Parameters.AddWithValue("@source", source ?? "");
			command.Parameters.AddWithValue("@campaign", campaignId ?? "");
			using SQLiteDataReader reader = command.ExecuteReader();
			return reader.Read() ? ReadRun(reader) : null;
		}
	}

	/// <summary>Runs newest first, each with its recipient count.</summary>
	public List<KeyValuePair<ReportRun, int>> ListRuns(int limit)
	{
		List<KeyValuePair<ReportRun, int>> list = new List<KeyValuePair<ReportRun, int>>();
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand("SELECT r.*, (SELECT COUNT(*) FROM rpt_messages m WHERE m.run_id = r.id) AS recipients FROM rpt_runs r ORDER BY r.started_ts DESC LIMIT @limit", connection);
			command.Parameters.AddWithValue("@limit", Math.Max(1, limit));
			using SQLiteDataReader reader = command.ExecuteReader();
			while (reader.Read())
			{
				list.Add(new KeyValuePair<ReportRun, int>(ReadRun(reader), Convert.ToInt32(reader["recipients"])));
			}
		}
		return list;
	}

	public int DeleteRun(string runId)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteTransaction transaction = connection.BeginTransaction();
			int removed;
			using (SQLiteCommand messages = new SQLiteCommand("DELETE FROM rpt_messages WHERE run_id = @id", connection, transaction))
			{
				messages.Parameters.AddWithValue("@id", runId ?? "");
				removed = messages.ExecuteNonQuery();
			}
			using (SQLiteCommand run = new SQLiteCommand("DELETE FROM rpt_runs WHERE id = @id", connection, transaction))
			{
				run.Parameters.AddWithValue("@id", runId ?? "");
				run.ExecuteNonQuery();
			}
			transaction.Commit();
			return removed;
		}
	}

	private static ReportRun ReadRun(SQLiteDataReader reader)
	{
		return new ReportRun
		{
			Id = Convert.ToString(reader["id"]) ?? "",
			Source = Convert.ToString(reader["source"]) ?? "",
			CampaignId = Convert.ToString(reader["campaign_id"]) ?? "",
			Name = Convert.ToString(reader["name"]) ?? "",
			Kind = Convert.ToString(reader["kind"]) ?? "numbers",
			Message = Convert.ToString(reader["message"]) ?? "",
			StartedTs = Convert.ToInt64(reader["started_ts"]),
			FinishedTs = Convert.ToInt64(reader["finished_ts"]),
			RetryOf = Convert.ToString(reader["retry_of"]) ?? ""
		};
	}

	// ----- messages ------------------------------------------------------------------------------

	public long InsertMessage(ReportMessage row)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand(@"INSERT INTO rpt_messages (run_id, target, chat_id, name, is_group, outcome, reason, sent_ts, delivered_ts, read_ts, replied_ts, reply_text, msg_id, ack, ack_state, tracking, checks, checked_ts)
VALUES (@run, @target, @chat, @name, @group, @outcome, @reason, @sent, @delivered, @read, @replied, @reply, @msg, @ack, @ackState, @tracking, @checks, @checked); SELECT last_insert_rowid();", connection);
			Bind(command, row);
			row.Id = Convert.ToInt64(command.ExecuteScalar());
			return row.Id;
		}
	}

	public void UpdateMessage(ReportMessage row)
	{
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand(@"UPDATE rpt_messages SET outcome = @outcome, reason = @reason, delivered_ts = @delivered, read_ts = @read, replied_ts = @replied, reply_text = @reply,
msg_id = @msg, ack = @ack, ack_state = @ackState, tracking = @tracking, checks = @checks, checked_ts = @checked WHERE id = @id", connection);
			Bind(command, row);
			command.Parameters.AddWithValue("@id", row.Id);
			command.ExecuteNonQuery();
		}
	}

	private static void Bind(SQLiteCommand command, ReportMessage row)
	{
		command.Parameters.AddWithValue("@run", row.RunId ?? "");
		command.Parameters.AddWithValue("@target", row.Target ?? "");
		command.Parameters.AddWithValue("@chat", row.ChatId ?? "");
		command.Parameters.AddWithValue("@name", row.Name ?? "");
		command.Parameters.AddWithValue("@group", row.IsGroup ? 1 : 0);
		command.Parameters.AddWithValue("@outcome", ReportsMath.NormalizeOutcome(row.Outcome));
		command.Parameters.AddWithValue("@reason", row.Reason ?? "");
		command.Parameters.AddWithValue("@sent", row.SentTs);
		command.Parameters.AddWithValue("@delivered", row.DeliveredTs);
		command.Parameters.AddWithValue("@read", row.ReadTs);
		command.Parameters.AddWithValue("@replied", row.RepliedTs);
		command.Parameters.AddWithValue("@reply", row.ReplyText ?? "");
		command.Parameters.AddWithValue("@msg", row.MsgId ?? "");
		command.Parameters.AddWithValue("@ack", row.Ack.HasValue ? (object)row.Ack.Value : DBNull.Value);
		command.Parameters.AddWithValue("@ackState", row.AckState ?? ReportsMath.AckPending);
		command.Parameters.AddWithValue("@tracking", row.Tracking ?? ReportsMath.TrackingActive);
		command.Parameters.AddWithValue("@checks", row.Checks);
		command.Parameters.AddWithValue("@checked", row.CheckedTs);
	}

	public List<ReportMessage> MessagesForRun(string runId)
	{
		return Query("SELECT * FROM rpt_messages WHERE run_id = @a ORDER BY id ASC", runId, null);
	}

	/// <summary>Every recipient whose message was sent (or skipped, or failed) at or after <paramref name="sinceTs"/>.</summary>
	public List<ReportMessage> MessagesSince(long sinceTs)
	{
		return Query("SELECT * FROM rpt_messages WHERE sent_ts >= @a ORDER BY sent_ts ASC", null, sinceTs);
	}

	/// <summary>Rows still being tracked, oldest check first.</summary>
	public List<ReportMessage> ActiveMessages(int limit)
	{
		return Query("SELECT * FROM rpt_messages WHERE tracking = 'active' AND outcome = 'sent' ORDER BY checked_ts ASC, id ASC LIMIT " + Math.Max(1, limit), null, null);
	}

	private List<ReportMessage> Query(string sql, string text, long? number)
	{
		List<ReportMessage> rows = new List<ReportMessage>();
		lock (Gate)
		{
			using SQLiteConnection connection = Open();
			using SQLiteCommand command = new SQLiteCommand(sql, connection);
			if (text != null)
			{
				command.Parameters.AddWithValue("@a", text);
			}
			else if (number.HasValue)
			{
				command.Parameters.AddWithValue("@a", number.Value);
			}
			using SQLiteDataReader reader = command.ExecuteReader();
			while (reader.Read())
			{
				rows.Add(ReadMessage(reader));
			}
		}
		return rows;
	}

	private static ReportMessage ReadMessage(SQLiteDataReader reader)
	{
		object ack = reader["ack"];
		return new ReportMessage
		{
			Id = Convert.ToInt64(reader["id"]),
			RunId = Convert.ToString(reader["run_id"]) ?? "",
			Target = Convert.ToString(reader["target"]) ?? "",
			ChatId = Convert.ToString(reader["chat_id"]) ?? "",
			Name = Convert.ToString(reader["name"]) ?? "",
			IsGroup = Convert.ToInt32(reader["is_group"]) != 0,
			Outcome = Convert.ToString(reader["outcome"]) ?? ReportsMath.OutcomeSent,
			Reason = Convert.ToString(reader["reason"]) ?? "",
			SentTs = Convert.ToInt64(reader["sent_ts"]),
			DeliveredTs = Convert.ToInt64(reader["delivered_ts"]),
			ReadTs = Convert.ToInt64(reader["read_ts"]),
			RepliedTs = Convert.ToInt64(reader["replied_ts"]),
			ReplyText = Convert.ToString(reader["reply_text"]) ?? "",
			MsgId = Convert.ToString(reader["msg_id"]) ?? "",
			Ack = ack == null || ack is DBNull ? (int?)null : Convert.ToInt32(ack),
			AckState = Convert.ToString(reader["ack_state"]) ?? ReportsMath.AckPending,
			Tracking = Convert.ToString(reader["tracking"]) ?? ReportsMath.TrackingActive,
			Checks = Convert.ToInt32(reader["checks"]),
			CheckedTs = Convert.ToInt64(reader["checked_ts"])
		};
	}
}
