using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using OpenPCR.BattleInputs;

namespace OpenPCR.Growth;

/// <summary>Read-only, version-specific formula tables. No singleton, resource search or Python dependency.</summary>
internal sealed class GrowthMasterData
{
	private readonly SqliteConnection connection;
	private readonly Tables data;
	private sealed class Tables
	{
		internal readonly object LoadGate = new();
		internal readonly ConcurrentDictionary<string, IReadOnlyList<Row>> Rows = new(StringComparer.Ordinal);
		internal readonly ConcurrentDictionary<IndexKey, Dictionary<(int, int), Row>> Indexes = new();
		internal readonly ConcurrentDictionary<IndexKey3, Dictionary<(int, int, int), Row>> Indexes3 = new();
		internal readonly ConcurrentDictionary<string, Dictionary<string, Row>> OtherIndexes = new(StringComparer.Ordinal);
		internal readonly ConcurrentDictionary<(string Table, string Column), Dictionary<int, Row[]>> Groups = new();
		internal readonly ConcurrentDictionary<bool, CachedSummonCatalog> SummonCatalogs = new();
		internal CachedLabyrinthCatalog? LabyrinthCatalog;
	}
	private readonly record struct IndexKey(string Table, string First, string? Second, bool Composite);
	private readonly record struct IndexKey3(string Table, string First, string Second, string Third);
	internal sealed record CachedSummonCatalog(
		Dictionary<int, SummonActionSpec[]> Relations,
		Dictionary<int, SummonDefinition> Definitions,
		(int EnemyId, bool IsLabyrinth)[] SummonEnemies);
	internal sealed record CachedLabyrinthCatalog(int[] RequiredMarkIds, int[] Action127TargetTypes);
	private static readonly object sharedGate = new();
	private static string? sharedPath;
	private static Tables? sharedTables;

	internal GrowthMasterData(SqliteConnection connection)
	{
		this.connection = connection;
		data = SharedTables(connection);
	}
	private static Tables SharedTables(SqliteConnection connection)
	{
		// Deployed read-only resources remain fixed for the worker's lifetime; updating them requires a restart.
		// Writable/in-memory databases retain per-calculator caches.
		if (connection.State != System.Data.ConnectionState.Open ||
			new SqliteConnectionStringBuilder(connection.ConnectionString).Mode != SqliteOpenMode.ReadOnly)
			return new Tables();
		string source = connection.DataSource;
		if (source.Length == 0 || source == ":memory:") return new Tables();
		string path = Path.GetFullPath(source);
		lock (sharedGate)
		{
			// Bound retention to the latest database identity; active calculators can finish with their own snapshot.
			// No connection, account input, calculator or mutable UnitData is retained here.
			if (sharedPath != path) { sharedPath = path; sharedTables = new Tables(); }
			return sharedTables!;
		}
	}
	internal IReadOnlyList<Row> Rows(string table)
	{
		if (data.Rows.TryGetValue(table, out var cached)) return cached;
		lock (data.LoadGate)
		{
			if (data.Rows.TryGetValue(table, out var rows)) return rows;
			using var command = connection.CreateCommand();
			command.CommandText = "SELECT * FROM \"" + table + "\"";
			using var reader = command.ExecuteReader();
			var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
			var ordinals = new Dictionary<string, int>(columns.Length, StringComparer.Ordinal);
			for (int i = 0; i < columns.Length; i++) ordinals.Add(columns[i], i);
			var result = new List<Row>();
			while (reader.Read())
			{
				// Column names/ordinals belong to the table; rows retain only their immutable SQLite values, equal values sharing one box.
				var values = new object[columns.Length];
				for (int i = 0; i < columns.Length; i++) values[i] = SharedBoxes.Share(reader.GetValue(i))!;
				result.Add(new Row(table, ordinals, values));
			}
			var readOnly = result.AsReadOnly();
			data.Rows[table] = readOnly;
			return readOnly;
		}
	}
	internal Row[] GroupBy(string table, string column, int value)
	{
		var key = (table, column);
		if (!data.Groups.TryGetValue(key, out var groups))
		{
			lock (data.LoadGate)
			{
				if (!data.Groups.TryGetValue(key, out groups))
				{
					var rows = Rows(table);
					var lists = new Dictionary<int, List<Row>>();
					for (int i = 0; i < rows.Count; i++)
					{
						var row = rows[i];
						int k = row.Int(column);
						if (!lists.TryGetValue(k, out var list)) lists.Add(k, list = new List<Row>());
						list.Add(row);
					}
					groups = new Dictionary<int, Row[]>(lists.Count);
					foreach (var pair in lists) groups.Add(pair.Key, pair.Value.ToArray());
					data.Groups[key] = groups;
				}
			}
		}
		return groups.TryGetValue(value, out var found) ? found : Array.Empty<Row>();
	}
	internal CachedSummonCatalog GetOrAddSummonCatalog(bool allowLabyrinth, Func<CachedSummonCatalog> build)
	{
		if (data.SummonCatalogs.TryGetValue(allowLabyrinth, out var cached)) return cached;
		lock (data.LoadGate)
		{
			if (data.SummonCatalogs.TryGetValue(allowLabyrinth, out cached)) return cached;
			cached = build();
			data.SummonCatalogs[allowLabyrinth] = cached;
			return cached;
		}
	}
	internal CachedLabyrinthCatalog GetOrAddLabyrinthCatalog(Func<CachedLabyrinthCatalog> build)
	{
		var cached = System.Threading.Volatile.Read(ref data.LabyrinthCatalog);
		if (cached is not null) return cached;
		lock (data.LoadGate)
		{
			cached = data.LabyrinthCatalog;
			if (cached is not null) return cached;
			cached = build();
			System.Threading.Volatile.Write(ref data.LabyrinthCatalog, cached);
			return cached;
		}
	}
	private Dictionary<(int, int), Row> Index1Or2(IndexKey key)
	{
		if (data.Indexes.TryGetValue(key, out var cached)) return cached;
		lock (data.LoadGate)
		{
			if (data.Indexes.TryGetValue(key, out var index)) return index;
			var rows = Rows(key.Table);
			index = new Dictionary<(int, int), Row>(rows.Count);
			for (int i = 0; i < rows.Count; i++)
			{
				var row = rows[i];
				index.Add((row.Int(key.First), key.Composite ? row.Int(key.Second!) : 0), row);
			}
			data.Indexes[key] = index;
			return index;
		}
	}
	private Dictionary<(int, int, int), Row> Index3(IndexKey3 key)
	{
		if (data.Indexes3.TryGetValue(key, out var cached)) return cached;
		lock (data.LoadGate)
		{
			if (data.Indexes3.TryGetValue(key, out var index)) return index;
			var rows = Rows(key.Table);
			index = new Dictionary<(int, int, int), Row>(rows.Count);
			for (int i = 0; i < rows.Count; i++)
			{
				var row = rows[i];
				index.Add((row.Int(key.First), row.Int(key.Second), row.Int(key.Third)), row);
			}
			data.Indexes3[key] = index;
			return index;
		}
	}
	internal Row? Find(string table, string column, int value)
		=> Index1Or2(new IndexKey(table, column, null, false)).GetValueOrDefault((value, 0));
	internal Row? Find(string table, string firstColumn, int firstValue, string secondColumn, int secondValue)
		=> Index1Or2(new IndexKey(table, firstColumn, secondColumn, true)).GetValueOrDefault((firstValue, secondValue));
	internal Row? Find(string table, string firstColumn, int firstValue, string secondColumn, int secondValue, string thirdColumn, int thirdValue)
		=> Index3(new IndexKey3(table, firstColumn, secondColumn, thirdColumn)).GetValueOrDefault((firstValue, secondValue, thirdValue));
	internal Row? Find(string table, params (string Column, int Value)[] keys)
	{
		if (keys.Length == 1) return Find(table, keys[0].Column, keys[0].Value);
		if (keys.Length == 2) return Find(table, keys[0].Column, keys[0].Value, keys[1].Column, keys[1].Value);
		if (keys.Length == 3) return Find(table, keys[0].Column, keys[0].Value, keys[1].Column, keys[1].Value, keys[2].Column, keys[2].Value);
		string indexKey = table + ":" + string.Join(",", keys.Select(key => key.Column));
		if (!data.OtherIndexes.TryGetValue(indexKey, out var other))
		{
			lock (data.LoadGate)
			{
				if (!data.OtherIndexes.TryGetValue(indexKey, out other))
				{
					other = new Dictionary<string, Row>(StringComparer.Ordinal);
					foreach (var row in Rows(table)) other.Add(string.Join(",", keys.Select(key => row.Int(key.Column).ToString(CultureInfo.InvariantCulture))), row);
					data.OtherIndexes[indexKey] = other;
				}
			}
		}
		return other.GetValueOrDefault(string.Join(",", keys.Select(key => key.Value.ToString(CultureInfo.InvariantCulture))));
	}
	internal Row Require(string table, string column, int value)
		=> Find(table, column, value) ?? throw new InvalidDataException($"Missing growth row: {table} ({column}, {value})");
	internal Row Require(string table, string firstColumn, int firstValue, string secondColumn, int secondValue)
		=> Find(table, firstColumn, firstValue, secondColumn, secondValue) ?? throw new InvalidDataException($"Missing growth row: {table} ({firstColumn}, {firstValue}),({secondColumn}, {secondValue})");
	internal Row Require(string table, string firstColumn, int firstValue, string secondColumn, int secondValue, string thirdColumn, int thirdValue)
		=> Find(table, firstColumn, firstValue, secondColumn, secondValue, thirdColumn, thirdValue) ?? throw new InvalidDataException($"Missing growth row: {table} ({firstColumn}, {firstValue}),({secondColumn}, {secondValue}),({thirdColumn}, {thirdValue})");
	internal Row Require(string table, params (string Column, int Value)[] keys)
		=> Find(table, keys) ?? throw new InvalidDataException("Missing growth row: " + table + " " + string.Join(",", keys));
	internal sealed class Row
	{
		private readonly string table;
		private readonly Dictionary<string, int> columns;
		private readonly object[] values;
		internal Row(string table, Dictionary<string, int> columns, object[] values) { this.table = table; this.columns = columns; this.values = values; }
		internal int Int(string column) => checked((int)Long(column));
		internal long Long(string column)
		{
			object value = Value(column);
			return value is long l ? l : Convert.ToInt64(value, CultureInfo.InvariantCulture);
		}
		internal float Float(string column)
		{
			object value = Value(column);
			return value is double d ? (float)d : value is long l ? (float)l : Convert.ToSingle(value, CultureInfo.InvariantCulture);
		}
		internal double Double(string column)
		{
			object value = Value(column);
			return value is double d ? d : value is long l ? (double)l : Convert.ToDouble(value, CultureInfo.InvariantCulture);
		}
		private object Value(string column) => columns.TryGetValue(column, out int ordinal) && values[ordinal] is not DBNull
			? values[ordinal] : throw new InvalidDataException("Missing/null growth column: " + table + "." + column);
	}
}
