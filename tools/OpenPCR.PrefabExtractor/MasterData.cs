using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AssetsTools.NET.Extra;
using Microsoft.Data.Sqlite;

namespace OpenPCR.PrefabExtractor;

/// <summary>Restore names in a private copy of the CN master database. No data rows are rebuilt.</summary>
internal static partial class MasterData
{
	internal const string BundleName = "masterdata_master.unity3d";

	// The named columns of the current client's battle and growth tables form the deployment baseline.
	// An external Rainbow may change the input hashes, but cannot weaken the output check.
	private static readonly string[] RequiredTables =
		"""
		ailment_data chara_story_status clan_battle_2_boss_data clan_battle_2_map_data clan_battle_period
		connect_rank_limit_common content_release_data dodge_tp_recovery e_reduction enemy_enable_voice enemy_ignore_skill_rf enemy_m_parts
		enemy_parameter enemy_talent_weakness equipment_data equipment_enhance_data equipment_enhance_rate
		ex_equipment_data ex_equipment_enhance_data ex_equipment_sub_status ex_equipment_sub_status_group
		exceed_level_stage exceed_level_unit except_er experience_talent_level experience_team extra_effect_data
		hp_drain_at labyrinth_difficulty_data labyrinth_difficulty_enemy_data labyrinth_enemy_parameter
		labyrinth_enhance_data labyrinth_enhance_node labyrinth_ex_quest_data_display
		labyrinth_npc_unit_data labyrinth_npc_unit_enhance_data labyrinth_quest_data
		labyrinth_quest_data_display labyrinth_relic labyrinth_relic_effect labyrinth_relic_effect_group
		labyrinth_relic_mark_effect labyrinth_setting labyrinth_skill_action_replace labyrinth_wave_group_data
		position_setting promotion_bonus relic_action_exec_time relic_skill_exec_time resist_data resist_variation_data
		skill_action skill_data sp_battle_voice spskill_lv_initialize_data talent talent_formation_bonus
		talent_formation_overwrite talent_skill_enhance_data talent_skill_enhance_level talent_skill_node talent_weakness
		team_skill_enhance_data team_skill_enhance_level team_skill_node tp_recovery_at
		unique_equip_enhance_rate unique_equipment_data unique_equipment_enhance_data
		unique_equipment_enhance_rate unique_equipment_rankup unit_attack_pattern unit_conversion unit_data
		unit_enemy_data unit_ex_equipment_slot unit_pos_adjustment unit_promotion unit_promotion_status unit_rarity
		unit_role_data unit_role_mastery_enhance_data unit_role_mastery_id unit_skill_data unit_skill_data_rf
		unit_status_coefficient unit_talent unit_unique_equipment unlock_rarity_6 unlock_skill_data
		wave_group_data
		""".Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

	internal static bool IsVersion(string version) => version.Length == 12 && version.All(char.IsAsciiDigit);
	internal static string DatabasePath(string root, string version)
		=> Path.Combine(Path.GetFullPath(root), "masterdata_" + version + ".db");

	internal static void Extract(Resources resources, string temporary, Rainbow rainbow)
	{
		using (var bundle = new UnityBundle(resources.Fetch(BundleName), BundleName))
		{
			var assets = bundle.OfType(AssetClassID.TextAsset).ToArray();
			if (assets.Length != 1) throw new InvalidDataException($"{BundleName}: expected one TextAsset, found {assets.Length}");
			File.WriteAllBytes(temporary, assets[0].TextBytes());
		}
		Restore(temporary, rainbow);
		Validate(temporary);
	}

	internal static void CheckSidecars(string path)
	{
		if (File.Exists(path + "-journal") || File.Exists(path + "-wal") || File.Exists(path + "-shm"))
			throw new InvalidDataException("Masterdata has SQLite sidecar files. Close writers and checkpoint the database first: " + path);
	}

	private static SqliteConnection Connect(string path, SqliteOpenMode mode)
	{
		CheckSidecars(path);
		Span<byte> header = stackalloc byte[20];
		using (var file = File.OpenRead(path))
		{
			if (file.Read(header) != header.Length || !header[..16].SequenceEqual("SQLite format 3\0"u8))
				throw new InvalidDataException("Expected a SQLite master database: " + path);
			if (header[18] != 1 || header[19] != 1)
				throw new InvalidDataException("Masterdata must use rollback journaling, not WAL: " + path);
		}
		return new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
	}

	private static Dictionary<string, HashSet<string>> Columns(SqliteConnection connection)
	{
		var tables = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
		using var command = connection.CreateCommand();
		command.CommandText = """
			SELECT t.name, c.name FROM sqlite_schema t JOIN pragma_table_info(t.name) c
			WHERE t.type='table' AND t.name NOT GLOB 'sqlite_*'
			""";
		using var reader = command.ExecuteReader();
		while (reader.Read())
		{
			string name = reader.GetString(0);
			if (!tables.TryGetValue(name, out var columns)) tables.Add(name, columns = new(StringComparer.Ordinal));
			columns.Add(reader.GetString(1));
		}
		return tables;
	}

	// The client also embeds table and column hashes in compound index names and SQLite autoindex names.
	[GeneratedRegex(@"(?<![0-9a-f])(?:v1_)?[0-9a-f]{64}(?![0-9a-f])")]
	private static partial Regex HashToken();

	internal static void Restore(string temporary, Rainbow rainbow)
	{
		using var connection = Connect(temporary, SqliteOpenMode.ReadWrite);
		connection.Open();
		var tables = Columns(connection);
		var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		int renamed = 0, renamedColumns = 0;
		foreach (var (table, columns) in tables)
		{
			var map = rainbow.Lookup(table);
			string name = map?.Name ?? table;
			if (!targets.Add(name)) throw new InvalidDataException("Conflicting table name: " + name);
			if (map == null) continue;
			renamed++;
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string column in columns)
			{
				string target = map.Columns.GetValueOrDefault(column, column);
				if (!seen.Add(target)) throw new InvalidDataException($"Conflicting column name: {name}.{target}");
				if (target != column) renamedColumns++;
			}
		}
		if (renamed == 0) throw new InvalidDataException("The Rainbow mapping matches no masterdata tables");

		using var command = connection.CreateCommand();
		command.CommandText = "PRAGMA schema_version";
		int version = checked(Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) + 1);
		command.CommandText = "SELECT rowid, name, tbl_name, sql FROM sqlite_schema ORDER BY rowid";
		var changes = new List<(long Row, string Name, string Table, string? Sql)>();
		using (var reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				string table = reader.GetString(2);
				if (rainbow.Lookup(table) is not { } map) continue;
				// Indexes and autoindexes use the same mapping as their owning table. A column
				// hash in a different table must never pick up this table's name by accident.
				string Replace(string text) => HashToken().Replace(text, match =>
					match.Value == table ? map.Name : map.Columns.GetValueOrDefault(match.Value, match.Value));
				changes.Add((reader.GetInt64(0), Replace(reader.GetString(1)), map.Name,
					reader.IsDBNull(3) ? null : Replace(reader.GetString(3))));
			}
		}

		// ALTER TABLE for every column would repeatedly reparse the entire schema. Change only the
		// catalog of the disposable file, then reload and validate the result before publication.
		using (var transaction = connection.BeginTransaction())
		{
			command.Transaction = transaction;
			command.CommandText = "PRAGMA writable_schema=ON";
			command.ExecuteNonQuery();
			command.CommandText = "UPDATE sqlite_schema SET name=$name, tbl_name=$table, sql=$sql WHERE rowid=$row";
			var name = command.Parameters.Add("$name", SqliteType.Text);
			var owner = command.Parameters.Add("$table", SqliteType.Text);
			var sql = command.Parameters.Add("$sql", SqliteType.Text);
			var row = command.Parameters.Add("$row", SqliteType.Integer);
			foreach (var change in changes)
			{
				name.Value = change.Name; owner.Value = change.Table; sql.Value = (object?)change.Sql ?? DBNull.Value; row.Value = change.Row;
				if (command.ExecuteNonQuery() != 1) throw new InvalidDataException("Cannot update masterdata schema row " + change.Row);
			}
			command.Parameters.Clear();
			command.CommandText = "PRAGMA schema_version=" + version.ToString(CultureInfo.InvariantCulture);
			command.ExecuteNonQuery();
			transaction.Commit();
		}
		command.Transaction = null;
		command.CommandText = "PRAGMA writable_schema=RESET; ANALYZE";
		command.ExecuteNonQuery();
		Console.WriteLine($"Restored {renamed} table names and {renamedColumns} column names.");
	}

	internal static void Validate(string path)
	{
		using var connection = Connect(path, SqliteOpenMode.ReadOnly);
		connection.Open();
		var tables = Columns(connection);
		var baseline = Rainbow.Builtin.Tables.ToDictionary(t => t.Name, StringComparer.Ordinal);
		foreach (string name in RequiredTables)
		{
			if (!tables.TryGetValue(name, out var columns)) throw new InvalidDataException("Missing masterdata table: " + name);
			foreach (string column in baseline[name].Columns.Values)
				if (!columns.Contains(column)) throw new InvalidDataException($"Missing masterdata column: {name}.{column}");
		}
		// RuntimeMasterData.PrepareEnemyLookupMisses also probes the mode-specific enemy tables.
		foreach (string mode in new[] { "event", "tower", "sekai", "shiori", "sre", "talent_quest", "abyss", "acn", "mirage", "seven", "mre", "invasion", "hunt", "empress" })
		{
			string name = mode + "_enemy_parameter", key = mode == "sekai" ? "sekai_enemy_id" : "enemy_id";
			if (!tables.TryGetValue(name, out var columns) || !columns.Contains(key))
				throw new InvalidDataException($"Missing masterdata lookup: {name}.{key}");
		}
		using var check = connection.CreateCommand();
		check.CommandText = "PRAGMA integrity_check";
		if (check.ExecuteScalar() is not "ok") throw new InvalidDataException("Masterdata failed SQLite integrity_check: " + path);
		int unknownTables = tables.Keys.Count(Rainbow.TableHash().IsMatch);
		int unknownColumns = tables.Values.Sum(c => c.Count(Rainbow.ColumnHash().IsMatch));
		if (unknownTables + unknownColumns > 0)
			Console.Error.WriteLine($"Warning: retained {unknownTables} hashed table names and {unknownColumns} hashed column names.");
	}
}
