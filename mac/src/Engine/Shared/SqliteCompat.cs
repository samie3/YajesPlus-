global using SQLiteCommand = Microsoft.Data.Sqlite.SqliteCommand;
global using SQLiteDataReader = Microsoft.Data.Sqlite.SqliteDataReader;
global using SQLiteTransaction = Microsoft.Data.Sqlite.SqliteTransaction;
global using SQLiteException = Microsoft.Data.Sqlite.SqliteException;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;

// The Windows app's contacts store (YajesPlus/Contacts/ContactStore.cs, linked unchanged) is written against
// System.Data.SQLite. On the Mac the same calls go to Microsoft.Data.Sqlite, which has native builds for Apple Silicon and
// Intel: the command, reader and transaction types are the same classes under the Windows names (global aliases above),
// and the connection takes the Windows connection string ("Data Source=...;Version=3;Pooling=False;").

namespace System.Data.SQLite
{
	public class SQLiteConnection : SqliteConnection
	{
		public SQLiteConnection(string connectionString) : base(Translate(connectionString))
		{
		}

		/// <summary>Keeps the keys Microsoft.Data.Sqlite knows (Data Source, Pooling, Mode, Cache...) and drops the
		/// System.Data.SQLite-only ones (Version).</summary>
		internal static string Translate(string connectionString)
		{
			List<string> parts = new List<string>();
			foreach (string part in (connectionString ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
			{
				int eq = part.IndexOf('=');
				string key = (eq > 0 ? part.Substring(0, eq) : part).Trim();
				if (key.Equals("Version", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				parts.Add(part.Trim());
			}
			return string.Join(";", parts.Where(p => p.Length > 0));
		}
	}
}
