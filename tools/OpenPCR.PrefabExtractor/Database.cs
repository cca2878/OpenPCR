using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Google.Protobuf;
using Microsoft.Data.Sqlite;

namespace OpenPCR.PrefabExtractor;

internal sealed record Column(string Name, string Kind);
internal sealed record Table(string Name, Column[] Columns, string[] PrimaryKey, string[] Scope, string[][] Indexes)
{
	/// <summary>The tables each source writes. A table written by several sources is listed under each, with that source's scope.</summary>
	public static readonly Dictionary<string, Table[]> Sources = Load();
	public static readonly Table Metadata = new("prefab_meta", [new Column("key", "t"), new Column("value", "t")], ["key"], [], []);
	/// <summary>The manifest bundles each extracted scope read: what an update compares with a newer manifest.</summary>
	public static readonly Table SourceBundles = new("source_bundle", [new Column("source", "t"), new Column("scope_key", "t"), new Column("bundle", "t"), new Column("md5", "t"), new Column("size", "i")], ["source", "scope_key", "bundle"], [], []);
	/// <summary>Bundle names; IDs are renumbered in name order after every run.</summary>
	public static readonly Table Bundles = new("bundle", [new Column("bundle_id", "i"), new Column("name", "t")], ["bundle_id"], [], [["name"]]);
	/// <summary>Derived: the effect a global path ID resolves to.</summary>
	public static readonly Table EffectResolutions = new("effect_resolution", [new Column("path_id", "i"), new Column("bundle_id", "i?"), new Column("state", "i")], ["path_id"], [], []);
	/// <summary>Derived: reachable effects and bone names of each prefab.</summary>
	public static readonly Table PrefabClosures = new("unit_prefab_closure", [new Column("prefab_id", "i"), new Column("closure", "proto")], ["prefab_id"], [], []);
	public static IEnumerable<Table> All => new[] { Metadata, SourceBundles, Bundles }.Concat(Sources.Values.SelectMany(t => t).DistinctBy(t => t.Name)).Concat([EffectResolutions, PrefabClosures]);
	private static Dictionary<string, Table[]> Load()
	{
		using var input = typeof(Table).Assembly.GetManifestResourceStream("OpenPCR.PrefabExtractor.Tables.json")!;
		var sources = JsonSerializer.Deserialize<Dictionary<string, Table[]>>(input, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
		foreach (var group in sources.Values.SelectMany(t => t).GroupBy(t => t.Name))
			if (group.Select(t => string.Join(";", t.Columns.Select(c => c.Name + ":" + c.Kind)) + "|" + string.Join(",", t.PrimaryKey)).Distinct().Count() != 1)
				throw new InvalidDataException("Sources disagree on the definition of table " + group.Key);
		return sources;
	}
	public static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
	public string Ddl()
	{
		string ColumnSql(Column c)
		{
			string type = c.Kind switch { "i" or "i?" or "bundle" => "INTEGER", "t" or "t?" => "TEXT", "f32" or "f64" or "f64?" or "blob" or "lz4proto" or "proto" => "BLOB", _ => throw new InvalidDataException(c.Kind) };
			string sql = Quote(c.Name) + " " + type + (c.Kind.EndsWith('?') ? "" : " NOT NULL");
			if (c.Kind is "f32" or "f64" or "f64?") sql += " CHECK(length(" + Quote(c.Name) + ")=" + (c.Kind == "f32" ? 4 : 8) + ")";
			return sql;
		}
		return "CREATE TABLE IF NOT EXISTS " + Quote(Name) + "(" + string.Join(",", Columns.Select(ColumnSql)) + ",PRIMARY KEY(" + string.Join(",", PrimaryKey.Select(Quote)) + "));" +
			string.Concat(Indexes.Select((cols, i) => "CREATE " + (Name == "bundle" ? "UNIQUE " : "") + "INDEX IF NOT EXISTS " + Quote("ix_" + Name + "_" + i) + " ON " + Quote(Name) + "(" + string.Join(",", cols.Select(Quote)) + ");"));
	}
}

/// <summary>A lz4proto value already compressed by <see cref="Rows.Pack"/>.</summary>
internal sealed record PackedProto(byte[] Bytes);

/// <summary>
/// Column kind <c>lz4proto</c>: a serialized protobuf message compressed by K4os.Compression.LZ4 <c>LZ4Pickler</c> at
/// <c>L12_MAX</c>. The pickle header carries the uncompressed length.
/// </summary>
internal static class Lz4Proto
{
	public static byte[] Pack(byte[] message) => K4os.Compression.LZ4.LZ4Pickler.Pickle(message, K4os.Compression.LZ4.LZ4Level.L12_MAX);
	public static byte[] Unpack(byte[] packed) => K4os.Compression.LZ4.LZ4Pickler.Unpickle(packed);
}

internal sealed class Rows : Dictionary<string, List<object?[]>>
{
	public Rows(string source) { foreach (var table in Table.Sources[source]) Add(table.Name, new()); }
	public void AddRow(string table, params object?[] values) => this[table].Add(values);
	/// <summary>Manifest bundles read while producing these rows.</summary>
	public List<BundleEntry> Bundles { get; } = new();
	/// <summary>Serialize and compress messages on the parsing thread, so the single writer stores packed bytes.</summary>
	public void Pack(string source)
	{
		foreach (var table in Table.Sources[source])
			for (int i = 0; i < table.Columns.Length; i++)
				foreach (var row in this[table.Name])
				{
					if (row[i] is IMessage message) row[i] = PrefabSerialization.Encode(message);
					if (table.Columns[i].Kind == "lz4proto" && row[i] is byte[] bytes) row[i] = new PackedProto(Lz4Proto.Pack(bytes));
				}
	}
}

internal sealed class Database : IDisposable
{
	/// <summary>The schema this build writes and the host reads.</summary>
	public const string SchemaVersion = "12";
	/// <summary>Metadata key of the resource version a complete sync brought the database to.</summary>
	public const string ResourceVersion = "resource_version";
	/// <summary>Schema 11 converts in place without reading bundles; earlier schemas need a rebuild.</summary>
	public static bool Upgradable(string schema) => schema == "11";
	public SqliteConnection Connection { get; }
	/// <summary>The opened database was raised from an upgradable schema inside this transaction.</summary>
	public bool Upgraded { get; private set; }
	private readonly SqliteTransaction transaction;
	public Database(string path)
	{
		bool initialize = !File.Exists(path) || new FileInfo(path).Length == 0;
		Connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
		Connection.Open();
		transaction = Connection.BeginTransaction();
		try
		{
			Execute(Table.Metadata.Ddl());
			string? schema = Meta("schema_version"), unity = Meta("unity_version");
			if (!initialize && (schema == null || unity == null)) throw new InvalidDataException("The existing file is not a prefab database: it records no " + (schema == null ? "schema_version" : "unity_version") + ".");
			if (unity != null && unity != UnitPrefabBuilder.UnityVersion) throw new InvalidDataException("The existing database has unity_version " + unity + ", which this build (" + UnitPrefabBuilder.UnityVersion + ") cannot update. Rebuild it with sync --rebuild.");
			if (schema != null && schema != SchemaVersion)
			{
				if (!Upgradable(schema)) throw new InvalidDataException("The existing database has schema_version " + schema + ", which this build (" + SchemaVersion + ") cannot update. Rebuild it with sync --rebuild.");
				SchemaUpgrade.From11(this); Upgraded = true;
			}
			foreach (var table in Table.All) Execute(table.Ddl());
			SetMeta("schema_version", SchemaVersion); SetMeta("unity_version", UnitPrefabBuilder.UnityVersion);
		}
		catch { Dispose(); throw; }
	}
	public SqliteCommand Command(string sql)
	{
		var command = Connection.CreateCommand(); command.Transaction = transaction; command.CommandText = sql; return command;
	}
	public void Execute(string sql) { using var command = Command(sql); command.ExecuteNonQuery(); }
	public string? Meta(string key)
	{
		using var command = Command("SELECT value FROM prefab_meta WHERE key=$key"); command.Parameters.AddWithValue("$key", key);
		return command.ExecuteScalar() as string;
	}
	/// <summary>Store a metadata value; null removes the key.</summary>
	public void SetMeta(string key, string? value)
	{
		using var command = Command(value == null ? "DELETE FROM prefab_meta WHERE key=$key" : "INSERT OR REPLACE INTO prefab_meta VALUES($key,$value)");
		command.Parameters.AddWithValue("$key", key); if (value != null) command.Parameters.AddWithValue("$value", value);
		command.ExecuteNonQuery();
	}
	public List<string> Keys(string table, string column)
	{
		using var command = Command("SELECT DISTINCT " + Table.Quote(column) + " FROM " + Table.Quote(table) + " ORDER BY " + Table.Quote(column));
		using var reader = command.ExecuteReader();
		var result = new List<string>(); while (reader.Read()) result.Add(Convert.ToString(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture)!);
		return result;
	}

	/// <summary>The ID of a bundle name, adding the name when <paramref name="add"/> is set.</summary>
	public long? BundleId(string name, bool add)
	{
		using var command = Command("SELECT bundle_id FROM bundle WHERE name=$name"); command.Parameters.AddWithValue("$name", name);
		if (command.ExecuteScalar() is long id) return id;
		if (!add) return null;
		using var insert = Command("INSERT INTO bundle VALUES((SELECT COALESCE(MAX(bundle_id),0)+1 FROM bundle),$name) RETURNING bundle_id"); insert.Parameters.AddWithValue("$name", name);
		return (long)insert.ExecuteScalar()!;
	}

	/// <summary>Values of the scope column that identify the rows one source key owns in <paramref name="table"/>.</summary>
	private IEnumerable<object> ScopeValues(string source, Table table, string key)
	{
		string column = table.Scope[0];
		if (column == "bundle_id")
		{
			IEnumerable<string> names = source switch
			{
				"cysp" => [$"spine_{key}_battle.cysp.unity3d", $"spine_{key}_common_battle.cysp.unity3d"],
				"mode_spine" or "skill_spine" => Sources.BundleNames(source, key, null),
				"skill_effect" or "circle_effect" => [key],
				_ => throw new InvalidDataException("No bundle scope for " + source)
			};
			foreach (string name in names) if (BundleId(name, false) is long id) yield return id;
		}
		else if (column == "key" && source == "mode_spine") yield return Sources.BundleNames(source, key, null).Single();
		else yield return key;
	}

	public void Write(string source, string key, Rows rows)
	{
		// Validate the entire result before replacing any scoped rows. An empty successful scope still clears old data.
		foreach (var table in Table.Sources[source])
		{
			var identities = new HashSet<string>(StringComparer.Ordinal);
			foreach (var row in rows[table.Name])
			{
				if (row.Length != table.Columns.Length) throw new InvalidDataException(table.Name + ": row width mismatch");
				for (int i = 0; i < row.Length; i++)
				{
					if (table.Columns[i].Kind == "lz4proto" && row[i] is not (byte[] or PackedProto or IMessage)) throw new InvalidDataException(table.Name + "." + table.Columns[i].Name + ": lz4proto column requires a message");
					if (table.Columns[i].Kind == "proto" && row[i] is not (byte[] or IMessage)) throw new InvalidDataException(table.Name + "." + table.Columns[i].Name + ": proto column requires a message");
					if (table.Columns[i].Kind == "bundle" && row[i] is not string) throw new InvalidDataException(table.Name + "." + table.Columns[i].Name + ": bundle column requires a bundle name");
				}
				string identity = Tree.Json(table.PrimaryKey.Select(name => row[Array.FindIndex(table.Columns, c => c.Name == name)]).ToArray());
				if (!identities.Add(identity)) throw new InvalidDataException(table.Name + ": duplicate primary key " + identity);
			}
		}
		foreach (var table in Table.Sources[source])
		{
			if (table.Scope.Length != 0)
			{
				if (table.Scope.Length != 1) throw new InvalidDataException("Unsupported composite scope: " + table.Name);
				using var delete = Command("DELETE FROM " + Table.Quote(table.Name) + " WHERE " + Table.Quote(table.Scope[0]) + "=$scope" + (table.Name == "skeleton" ? " AND kind=$kind" : ""));
				var scope = delete.Parameters.Add("$scope", SqliteType.Text);
				if (table.Name == "skeleton") delete.Parameters.AddWithValue("$kind", source == "spine" ? 1 : 2);
				foreach (var value in ScopeValues(source, table, key)) { scope.Value = value; delete.ExecuteNonQuery(); }
			}
			Insert(table, rows[table.Name]);
		}
		using (var clear = Command("DELETE FROM source_bundle WHERE source=$source AND scope_key=$key"))
		{
			clear.Parameters.AddWithValue("$source", source); clear.Parameters.AddWithValue("$key", key); clear.ExecuteNonQuery();
		}
		using var record = Command("INSERT INTO source_bundle VALUES($source,$key,$bundle,$md5,$size)");
		record.Parameters.AddWithValue("$source", source); record.Parameters.AddWithValue("$key", key);
		var bundle = record.Parameters.Add("$bundle", SqliteType.Text); var md5 = record.Parameters.Add("$md5", SqliteType.Text); var size = record.Parameters.Add("$size", SqliteType.Integer);
		foreach (var entry in rows.Bundles) { bundle.Value = entry.Name; md5.Value = entry.Md5; size.Value = entry.Size; record.ExecuteNonQuery(); }
	}

	/// <summary>Insert rows, storing bundle names as IDs and messages in their column encoding.</summary>
	public void Insert(Table table, IEnumerable<object?[]> rows)
	{
		using var insert = Command("INSERT OR REPLACE INTO " + Table.Quote(table.Name) + " VALUES(" + string.Join(",", table.Columns.Select((_, i) => "$p" + i)) + ")");
		foreach (var (column, i) in table.Columns.Select((c, i) => (c, i))) insert.Parameters.AddWithValue("$p" + i, DBNull.Value);
		foreach (var row in rows)
		{
			for (int i = 0; i < row.Length; i++)
				insert.Parameters[i].Value = table.Columns[i].Kind == "bundle" ? BundleId((string)row[i]!, true)! : Pack(table.Columns[i].Kind, row[i]);
			insert.ExecuteNonQuery();
		}
	}

	// Effect component messages can require a new extraction without changing the SQLite schema
	// or the bundle digest. Refresh exactly the affected scopes, including converted schema 11 rows.
	internal static HashSet<string> OutdatedEffectBundles(SqliteConnection connection, SqliteTransaction? transaction = null)
	{
		using var command = connection.CreateCommand();
		command.Transaction = transaction;
		command.CommandText = "SELECT b.name,e.data FROM effect e JOIN bundle b USING(bundle_id)";
		using var rows = command.ExecuteReader();
		var stale = new HashSet<string>(StringComparer.Ordinal);
		while (rows.Read())
		{
			string key = rows.GetString(0);
			if (!stale.Contains(key) && Pcr.Prefab.EffectComponent.Parser.ParseFrom((byte[])rows[1]).FormatVersion != Products.EffectFormat)
				stale.Add(key);
		}
		return stale;
	}

	internal Update.Plan PlanUpdate(string source, IReadOnlyList<string> keys, Resources resources)
	{
		var refresh = source == "skill_effect" ? OutdatedEffectBundles(Connection, transaction) : null;
		return Update.For(source, keys, SourceBundles(source), resources, refresh);
	}

	/// <summary>Recorded manifest bundles per scope key of one source.</summary>
	public Dictionary<string, List<BundleEntry>> SourceBundles(string source)
	{
		using var command = Command("SELECT scope_key,bundle,md5,size FROM source_bundle WHERE source=$source ORDER BY scope_key,bundle");
		command.Parameters.AddWithValue("$source", source);
		using var reader = command.ExecuteReader();
		var result = new Dictionary<string, List<BundleEntry>>(StringComparer.Ordinal);
		while (reader.Read())
		{
			string key = reader.GetString(0);
			if (!result.TryGetValue(key, out var list)) result[key] = list = new();
			list.Add(new BundleEntry(reader.GetString(1), "", "", reader.GetString(2), reader.GetInt64(3)));
		}
		return result;
	}
	private static object Pack(string kind, object? value)
	{
		if (value == null) return DBNull.Value;
		if (kind is "f32") { if (value is byte[] raw32) return raw32; var bytes = new byte[4]; BinaryPrimitives.WriteSingleLittleEndian(bytes, Convert.ToSingle(value)); return bytes; }
		if (kind is "f64" or "f64?") { if (value is byte[] raw) return raw; var bytes = new byte[8]; BinaryPrimitives.WriteDoubleLittleEndian(bytes, Convert.ToDouble(value)); return bytes; }
		if (value is IMessage message) value = PrefabSerialization.Encode(message);
		if (kind == "lz4proto") return value is PackedProto packed ? packed.Bytes : Lz4Proto.Pack(value as byte[] ?? throw new InvalidDataException("lz4proto column requires a message"));
		return value is bool flag ? (flag ? 1 : 0) : value;
	}

	/// <summary>Recompute what depends on more than one source scope: bundle IDs, particle lifetimes, global effect resolution and prefab closures.</summary>
	public void Derive() => Derivation.Run(this);

	public void Commit() => transaction.Commit();
	/// <summary>A complete database has rows in every table the host cannot run without.</summary>
	public void RequireComplete()
	{
		// Optional tables (for example authored tweeners) may be empty.
		string[] required = ["equipment_skill", "unit_prefab", "unit_prefab_closure", "skeleton", "spine_asset", "animation", "battle_manager_field", "battle_manager_transform",
			"circle_effect_child", "effect", "effect_particle", "effect_asset", "effect_bundle", "effect_resolution", "bundle"];
		foreach (string name in required)
		{
			using var command = Command("SELECT COUNT(*) FROM " + Table.Quote(name));
			if ((long)command.ExecuteScalar()! == 0) throw new InvalidDataException("The resource version provides nothing for the required table " + name);
		}
		foreach (var (sql, what) in new[] { ("SELECT COUNT(*) FROM skeleton WHERE kind=1", "unit skeletons"), ("SELECT COUNT(*) FROM skeleton WHERE kind=2", "mode-change skeletons"),
			("SELECT COUNT(*) FROM spine_asset WHERE kind IN (1,2)", "unit Spine assets"), ("SELECT COUNT(*) FROM spine_asset WHERE kind=3", "mode-change Spine assets"), ("SELECT COUNT(*) FROM spine_asset WHERE kind=4", "skill-effect Spine assets") })
		{
			using var command = Command(sql);
			if ((long)command.ExecuteScalar()! == 0) throw new InvalidDataException("The resource version provides no " + what);
		}
	}
	public void Dispose() { transaction.Dispose(); Connection.Dispose(); }
}
