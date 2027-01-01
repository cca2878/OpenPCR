using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using OpenPCR.PrefabExtractor;
using Cli = OpenPCR.PrefabExtractor.Program;

/// <summary>Synthetic SQLite fixtures, no CDN, game resources or third-party tools.</summary>
internal static class MasterDataTests
{
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
		connection.Open();
		return connection;
	}

	private static void Execute(string path, string sql)
	{
		using var connection = Open(path);
		using var command = connection.CreateCommand();
		command.CommandText = sql;
		command.ExecuteNonQuery();
	}

	private static Rainbow Parse(string json)
	{
		using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(json));
		return Rainbow.Parse(bytes);
	}

	internal static async Task Run(string scratch, Action<bool, string> check, Action<Action, string> reject)
	{
		const string version = "202612311512";
		string root = Path.Combine(scratch, "master data #1");
		Directory.CreateDirectory(root);
		string[] master = ["masterdata", "--resources", root, "--version", version];
		string[] sync = ["sync", "--resources", root, "--version", version];
		check(Request.Parse(master) is { WithMasterData: true, Rebuild: false }, "standalone masterdata");
		check(Request.Parse(sync) is { WithMasterData: false }, "plain sync keeps its existing scope");
		check(Request.Parse([.. sync, "--with-masterdata", "--rainbow", "external.json", "--rebuild"]) is
		{ WithMasterData: true, RainbowPath: "external.json", Rebuild: true }, "joint rebuild with a custom mapping");
		reject(() => Request.Parse([.. sync, "--rainbow", "external.json"]), "ignored Rainbow on a prefab-only sync");
		reject(() => Request.Parse([.. sync, "--with-masterdata", "--source", "unit_prefab"]), "partial joint sync");
		reject(() => Request.Parse([.. master, "--source", "unit_prefab"]), "prefab option on masterdata");
		reject(() => Request.Parse([.. master, "--rainbow"]), "missing Rainbow path");
		reject(() => Request.Parse(["masterdata", "--resources", root, "--version", "123"]), "short master version");
		check(await Cli.Main([.. master, "--cache", root]) == 1, "uncached offline request");
		check(await Cli.Main(["status", "--resources", root, "--version", version, "--with-masterdata"]) == 1, "missing masterdata");

		string table = "v1_" + new string('a', 64), alias = "v1_" + new string('b', 64);
		string id = new string('c', 64), value = new string('d', 64), extra = new string('e', 64);
		string mapping = $$"""
			{ "{{table}}": { "{{id}}":"unit_id", "--table_name":"unit_data", "{{value}}":"unit_name" },
			  "{{alias}}": { "--table_name":"unit_data" } }
			""";
		string external = Path.Combine(root, "external.json");
		File.WriteAllText(external, mapping);
		var rainbow = Rainbow.Load(external);
		check(rainbow.Lookup(table)!.Columns[id] == "unit_id", "named columns in an external mapping");
		reject(() => Parse("{}"), "empty Rainbow");
		reject(() => Parse(mapping.Replace(table, "v1_ab")), "short table hash");
		reject(() => Parse(mapping.Replace(id, "not-a-hash")), "malformed column hash");
		reject(() => Parse(mapping.Replace("unit_name", "UNIT_ID")), "conflicting column names");
		reject(() => Parse(mapping.Replace("unit_name", "x'")), "non-identifier value");
		reject(() => Parse(mapping.Replace("--table_name", extra)), "missing --table_name");
		try { Parse(mapping.Replace(value, id)); throw new Exception("Accepted a duplicate Rainbow key"); }
		catch (JsonException) { check(true, "duplicate key rejected"); }

		string raw = Path.Combine(root, "fixture.db");
		Execute(raw, $"""
			CREATE TABLE '{table}' ('{extra}' BLOB, '{value}' TEXT, '{id}' INTEGER, PRIMARY KEY ('{id}', '{value}'));
			CREATE INDEX '{table}_0_{value}' ON '{table}'('{value}');
			CREATE TABLE '{alias}' ('{extra}' INTEGER);
			INSERT INTO '{table}' VALUES (X'00FF', '{id}', 42);
			ANALYZE;
			""");
		reject(() => MasterData.Restore(raw, rainbow), "two live tables resolve to the same name");
		Execute(raw, $"DROP TABLE '{alias}'; CREATE TABLE unmapped ('{id}' TEXT);");
		reject(() => MasterData.Restore(raw, Rainbow.Builtin), "unrelated Rainbow");
		MasterData.Restore(raw, rainbow);
		using (var db = Open(raw))
		{
			using var query = db.CreateCommand();
			query.CommandText = $"SELECT hex(\"{extra}\") FROM unit_data INDEXED BY unit_data_0_unit_name WHERE unit_id=42 AND unit_name='{id}'";
			check(query.ExecuteScalar() is "00FF", "permuted columns, unmapped BLOB, data and explicit index preserved");
			query.CommandText = "SELECT count(*) FROM sqlite_schema WHERE name='sqlite_autoindex_unit_data_1' AND sql IS NULL";
			check(query.ExecuteScalar() is 1L, "composite primary key autoindex preserved");
			query.CommandText = "SELECT name FROM pragma_table_info('unmapped')";
			check(query.ExecuteScalar() as string == id, "an unrelated table retains its own column hash");
			query.CommandText = "PRAGMA integrity_check";
			check(query.ExecuteScalar() is "ok", "restored schema reopens and passes integrity_check");
		}
		reject(() => MasterData.Validate(raw), "missing required tables");

		// Exercise the consumer check without retaining any actual masterdata rows.
		string target = MasterData.DatabasePath(root, version);
		check(!Rainbow.Builtin.Tables.Any(t => t.Name is "unit_unique_equip" or "unique_equipment_bonus"),
			"the 12.6.1 mapping omits both retired equipment tables");
		string ddl = string.Join('\n', Rainbow.Builtin.Tables.Select(t =>
			$"CREATE TABLE {Table.Quote(t.Name)} ({string.Join(',', t.Columns.Values.Select(Table.Quote))});"));
		Execute(target, "BEGIN; " + ddl + " COMMIT;");
		byte[] digest = SHA256.HashData(File.ReadAllBytes(target));
		check(await Cli.Main(master) == 0 && digest.SequenceEqual(SHA256.HashData(File.ReadAllBytes(target))), "existing deployment works offline and stays unchanged");
		string part = target + ".part";
		File.WriteAllText(target + "-wal", "in use");
		reject(() => Cli.PublishMaster(part, target, true, () => { }), "never replace a database with SQLite sidecars");
		File.Delete(target + "-wal");
		File.WriteAllText(part, "replacement");
		reject(() => Cli.PublishMaster(part, target, true, () => throw new InvalidDataException("failed prefab publication")), "joint update failure");
		check(digest.SequenceEqual(SHA256.HashData(File.ReadAllBytes(target))) && !File.Exists(part + ".backup"), "joint update restores original master");
		foreach (string tableName in new[] { "connect_rank_limit_common", "labyrinth_npc_unit_data", "labyrinth_npc_unit_enhance_data",
			"talent_skill_enhance_level", "talent_skill_enhance_data", "team_skill_enhance_level", "team_skill_enhance_data" })
		{
			Execute(target, $"ALTER TABLE {tableName} RENAME TO missing_table");
			reject(() => MasterData.Validate(target), "missing required table " + tableName);
			Execute(target, $"ALTER TABLE missing_table RENAME TO {tableName}");
		}
		foreach (string mode in new[] { "invasion", "hunt", "empress" })
		{
			Execute(target, $"ALTER TABLE {mode}_enemy_parameter RENAME COLUMN enemy_id TO missing_key");
			reject(() => MasterData.Validate(target), "missing enemy lookup key for " + mode);
			Execute(target, $"ALTER TABLE {mode}_enemy_parameter RENAME COLUMN missing_key TO enemy_id");
		}
		MasterData.Validate(target);
		Execute(target, "ALTER TABLE skill_data RENAME COLUMN skill_id TO wrong_name");
		reject(() => MasterData.Validate(target), "missing required column");
		Execute(target, "ALTER TABLE skill_data RENAME COLUMN wrong_name TO skill_id; DROP TABLE unit_unique_equipment");
		reject(() => MasterData.Validate(target), "missing current unit_unique_equipment table");
		File.Delete(target);
		File.WriteAllText(part, "new file");
		reject(() => Cli.PublishMaster(part, target, false, () => throw new InvalidDataException("failed prefab publication")), "joint create failure");
		check(!File.Exists(target), "failed first deployment leaves no master");
		File.WriteAllText(target, "invalid database");
		check(await Cli.Main(master) == 1 && File.ReadAllText(target) == "invalid database", "invalid existing database fails without overwrite");
	}
}
