using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;

namespace OpenPCR.Host;

/// <summary>
/// Prepared read-only statements kept with their connection, outside battle and checkpoint graphs.
/// Callers bind every parameter before each execution.
/// </summary>
internal static class PreparedStatements
{
	private static readonly ConditionalWeakTable<SqliteConnection, Dictionary<string, SqliteCommand>> statements = new();
	internal static SqliteCommand Get(SqliteConnection connection, string sql, params (string Name, SqliteType Type)[] parameters)
	{
		var map = statements.GetOrCreateValue(connection);
		if (!map.TryGetValue(sql, out var command))
		{
			command = connection.CreateCommand();
			command.CommandText = sql;
			foreach (var (name, type) in parameters) command.Parameters.Add(name, type);
			command.Prepare();
			map.Add(sql, command);
		}
		return command;
	}
}
