using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Google.Protobuf;
using Microsoft.Data.Sqlite;
using OpenPCR.PrefabExtractor;
using Pcr.Prefab;

/// <summary>Schema 11 databases upgrade to schema 12 inside the extraction transaction, from their rows alone.</summary>
internal static class SchemaUpgradeTests
{
	internal static void Run(string scratch, Action<bool, string> check, Action<Action, string> reject)
	{
		string root = Path.Combine(scratch, "schema-upgrade"), path = OpenPCR.PrefabExtractor.Program.DatabasePath(root, "202601010000");
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		using (var stream = typeof(SchemaUpgradeTests).Assembly.GetManifestResourceStream("schema11.sql")!)
		using (var connection = Open(path))
		{
			Execute(connection, new StreamReader(stream).ReadToEnd());
			Execute(connection, "INSERT INTO prefab_meta VALUES('schema_version','11'),('unity_version','6000.0.58f2'),('resource_version','202601010000')");
			var tree = new UnitPrefab { PrefabId = 100101, FormatVersion = 1, UnityVersion = "6000.0.58f2", SourceSha256 = new string('a', 64) };
			using (var command = connection.CreateCommand())
			{
				command.CommandText = "INSERT INTO prefab_tree VALUES(100101,$sha,'6000.0.58f2','failed',$tree)";
				command.Parameters.AddWithValue("$sha", tree.SourceSha256); command.Parameters.AddWithValue("$tree", tree.ToByteArray()); command.ExecuteNonQuery();
			}
			Execute(connection, "INSERT INTO equipment_skill VALUES(123,'a/all_equipment_skill_123.unity3d','assets/equipment_skill_123.asset'," +
				"'{\"KnockAnimationCurve\":{\"m_Curve\":[{\"time\":0,\"value\":1.25,\"inSlope\":-0.0,\"outSlope\":0,\"inWeight\":0,\"outWeight\":0,\"weightedMode\":0}],\"m_PreInfinity\":2,\"m_PostInfinity\":2,\"m_RotationOrder\":4}," +
				"\"KnockDownAnimationCurve\":{\"m_Curve\":[],\"m_PreInfinity\":2,\"m_PostInfinity\":2,\"m_RotationOrder\":4},\"EffectType\":1}')");
			Execute(connection, "INSERT INTO circle_effect_child VALUES('a/all_circle.unity3d','fx_circle',0,x'00000080',x'0000A03F')");
			// One unit animation: a Rotate timeline whose frames the host reads from the columns.
			var v1 = new SpineAnimationV1 { FormatVersion = 1, Timelines = { new SpineTimeline { Kind = SpineTimelineKind.Rotate, Index = 0, Times = { 0f, 1f }, Values = { -0.0f, 90f }, CurveTypes = ByteString.CopyFrom(1) } } };
			using (var command = connection.CreateCommand())
			{
				command.CommandText = "INSERT INTO cysp_animation VALUES('100101','idle','idle','spine_100101_battle.cysp.unity3d',0,0,0,$duration); INSERT INTO cysp_pose VALUES('100101','spine_100101_battle.cysp.unity3d','idle',$timelines)";
				command.Parameters.AddWithValue("$duration", BitConverter.GetBytes(1.5)); command.Parameters.AddWithValue("$timelines", Zlib(v1.ToByteArray())); command.ExecuteNonQuery();
			}
			using (var command = connection.CreateCommand())
			{
				command.CommandText = "INSERT INTO skill_effect_component VALUES('a/all_fx.unity3d',-9007199254740993,0,'SkillEffectCtrl','fx_plain',1,0,0,$zero,$zero,$z); " +
					"INSERT INTO skill_effect_component_data VALUES('a/all_fx.unity3d',7,-9007199254740993,0,'{\"m_Enabled\":1,\"TweenerList\":[],\"TweenRotList\":[],\"isCommon\":0,\"seType\":2}'); " +
					"INSERT INTO skill_effect_bundle VALUES('a/all_fx.unity3d'); INSERT INTO source_bundle VALUES('firearm','100101','old.unity3d','00',1); INSERT INTO source_bundle VALUES('battle_manager','0','bdl_battlespinecontroller.unity3d','00',1),('battle_manager','0','bdl_battlemanager.unity3d','00',1)";
				command.Parameters.AddWithValue("$zero", BitConverter.GetBytes(0.0)); command.Parameters.AddWithValue("$z", BitConverter.GetBytes(-0.0)); command.ExecuteNonQuery();
			}
		}
		byte[] original = SHA256.HashData(File.ReadAllBytes(path));
		reject(() => { using var failed = new Database(path); }, "a schema 11 prefab tree that was not extracted blocks the upgrade");
		check(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(original), "a failed upgrade leaves the database file as it was");
		using (var connection = Open(path)) Execute(connection, "UPDATE prefab_tree SET extract_status='ok'");
		using (var upgrade = new Database(path)) check(upgrade.Upgraded && upgrade.Meta("schema_version") == "12", "schema 11 upgrades in the extraction transaction");
		using (var connection = Open(path))
		{
			check((string)Scalar(connection, "SELECT value FROM prefab_meta WHERE key='schema_version'") == "11", "an uncommitted upgrade rolls back its metadata");
			check((long)Scalar(connection, "SELECT count(*) FROM sqlite_master WHERE name='effect'") == 0, "an uncommitted upgrade rolls back its tables");
		}
		using (var upgrade = new Database(path)) { upgrade.Derive(); upgrade.Commit(); }
		using (var connection = Open(path))
		{
			check((long)Scalar(connection, "SELECT count(*) FROM sqlite_master WHERE name IN ('prefab_tree','skill_effect_component','cysp_pose','equipment_skill_v11','circle_effect_child_v11')") == 0, "retired schema 11 tables are dropped");
			check((long)Scalar(connection, "SELECT count(*) FROM source_bundle WHERE source='firearm'") == 0, "provenance of the retired firearm source is dropped");
			check((string)Scalar(connection, "SELECT group_concat(bundle) FROM source_bundle WHERE source='battle_manager'") == "bdl_battlemanager.unity3d", "provenance of the retired battle spine transform bundle is dropped");
			var equipment = EquipmentSkill.Parser.ParseFrom((byte[])Scalar(connection, "SELECT data FROM equipment_skill WHERE skill_id=123"));
			check(equipment.FormatVersion == 1 && equipment.EffectType == 1 && BitConverter.SingleToInt32Bits(equipment.KnockAnimationCurve.Keys.Single().InSlope) == int.MinValue && equipment.KnockDownAnimationCurve.Keys.Count == 0,
				"equipment JSON becomes its message with negative zero");
			check((string)Scalar(connection, "SELECT b.name FROM equipment_skill e JOIN bundle b USING(bundle_id)") == "a/all_equipment_skill_123.unity3d", "bundle names become bundle IDs");
			check((string)Scalar(connection, "SELECT hex(local_position_x)||hex(start_pitch) FROM circle_effect_child") == "000000800000A03F", "circle child floats keep their bytes");
			var animation = SpineAnimation.Parser.ParseFrom(Lz4Proto.Unpack((byte[])Scalar(connection, "SELECT timelines FROM animation")));
			check(animation.FormatVersion == 2 && animation.Duration == 1.5 && animation.Entries.SequenceEqual([(int)SpineTimelineKind.Rotate, 0, 2, (int)SpineTimelineStorage.Pose])
				&& BitConverter.SingleToInt32Bits(animation.PoseFrames[1]) == int.MinValue && animation.PoseFrames[3] == 90f && animation.PoseCurveTypes.ToByteArray().SequenceEqual(new byte[] { 1 }), "version 1 timelines become columns");
			using (var command = connection.CreateCommand())
			{
				command.CommandText = "SELECT path_id, component_count, repeat, particle_state, hex(root_z), data FROM effect"; using var row = command.ExecuteReader(); row.Read();
				var data = EffectComponent.Parser.ParseFrom((byte[])row[5]);
				check(row.GetInt64(0) == -9007199254740993L && row.GetInt64(1) == 1 && row.GetInt64(2) == 1 && row.GetInt64(3) == 0 && row.GetString(4) == "0000000000000080" && data.Enabled == 1 && data.SeType == 2,
					"an effect component becomes its effect row");
			}
			check((long)Scalar(connection, "SELECT state FROM effect_resolution WHERE path_id=-9007199254740993") == 0 && (long)Scalar(connection, "SELECT count(*) FROM unit_prefab_closure") == 1, "derived tables are built");
		}
		string different = Path.Combine(scratch, "schema-upgrade-different.sqlite3"); File.Copy(path, different);
		using (var connection = Open(different))
		using (var command = connection.CreateCommand())
		{
			var changed = new EquipmentSkill { FormatVersion = 1, EffectType = 1, KnockAnimationCurve = new Curve { PreInfinity = 2, PostInfinity = 2, RotationOrder = 4, Keys = { new CurveKey { Value = 1.25f } } }, KnockDownAnimationCurve = new Curve { PreInfinity = 2, PostInfinity = 2, RotationOrder = 4 } };
			command.CommandText = "UPDATE equipment_skill SET data=$data"; command.Parameters.AddWithValue("$data", changed.ToByteArray()); command.ExecuteNonQuery();
		}
		check(DatabaseComparison.Compare(path, path) == 0 && DatabaseComparison.Compare(different, path) == 1, "database comparison sees a signed zero inside a message");
	}
	private static byte[] Zlib(byte[] data)
	{
		using var output = new MemoryStream();
		using (var zlib = new System.IO.Compression.ZLibStream(output, System.IO.Compression.CompressionLevel.Optimal, true)) zlib.Write(data);
		return output.ToArray();
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()); connection.Open(); return connection;
	}
	private static void Execute(SqliteConnection connection, string sql) { using var command = connection.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery(); }
	private static object Scalar(SqliteConnection connection, string sql) { using var command = connection.CreateCommand(); command.CommandText = sql; return command.ExecuteScalar()!; }
}
