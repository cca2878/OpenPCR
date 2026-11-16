using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Elements.Battle.Core;
using Microsoft.Data.Sqlite;
using OpenPCR.Host;

internal static class EquipmentSkillResourceTests
{
	internal static void Run(Action<bool, string> check)
	{
		string root = Path.Combine(Path.GetTempPath(), "openpcr-equipment-" + Guid.NewGuid());
		const string version = "200001010000";
		Directory.CreateDirectory(Path.Combine(root, "masterdata"));
		Directory.CreateDirectory(Path.Combine(root, "prefab"));
		try
		{
			using (var master = Open(Path.Combine(root, "masterdata", version + "_unhashed.db")))
			using (var command = master.CreateCommand()) { command.CommandText = "CREATE TABLE unit_data(unit_id INTEGER); CREATE TABLE skill_data(skill_id INTEGER); CREATE TABLE enemy_parameter(enemy_id INTEGER)"; command.ExecuteNonQuery(); }
			using var prefab = Open(Path.Combine(root, "prefab", "unit_prefab_native.sqlite3"));
			void Execute(string sql) { using var command = prefab.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery(); }
			Execute("CREATE TABLE prefab_meta(key TEXT PRIMARY KEY,value TEXT); INSERT INTO prefab_meta VALUES('schema_version','11'),('unity_version','6000.0.58f2'); CREATE TABLE equipment_skill(skill_id INTEGER PRIMARY KEY,bundle TEXT,asset_path TEXT,data TEXT)");
			var key = new { time = 0f, value = 1.25f, inSlope = -0.0f, outSlope = 0f, inWeight = 0f, outWeight = 0f, weightedMode = 0 };
			var curve = new { m_PreInfinity = 2, m_PostInfinity = 2, m_RotationOrder = 4, m_Curve = new[] { key } };
			string data = JsonSerializer.Serialize(new { KnockAnimationCurve = curve, KnockDownAnimationCurve = curve, EffectType = 1 });
			void Store(string json, string bundle = "a/all_equipment_skill_123.unity3d", string path = "assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_123.asset")
			{
				using var command = prefab.CreateCommand(); command.CommandText = "INSERT OR REPLACE INTO equipment_skill VALUES(123,$bundle,$path,$data)";
				command.Parameters.AddWithValue("$bundle", bundle); command.Parameters.AddWithValue("$path", path); command.Parameters.AddWithValue("$data", json); command.ExecuteNonQuery();
			}
			void Reject(Action action, string message)
			{
				bool rejected = false;
				try { action(); } catch (Exception error) when (error is InvalidDataException or NotSupportedException or System.Collections.Generic.KeyNotFoundException or JsonException) { rejected = true; }
				check(rejected, message);
			}
			using (var databases = new ResourceDatabases(root, version))
			{
				Store(data);
				var resources = new EquipmentSkillResources(databases);
				var skill = resources.Read(123);
				check(skill.EffectType == eEffectType.NONE && skill.KnockAnimationCurve.Evaluate(0) == 1.25f && skill.KnockDownAnimationCurve.Evaluate(0) == 1.25f, "Equipment curves and effect type load from SQLite without a sidecar.");
				check(ReferenceEquals(skill, resources.Read(123)), "Equipment skill identity is cached per session.");
				Reject(() => resources.Read(0), "Nonpositive equipment ID is rejected.");
				Reject(() => resources.Read((long)int.MaxValue + 1), "Out-of-range equipment ID is rejected.");
				Reject(() => resources.Read(999), "Missing equipment skill is rejected.");
				Store(data, "wrong"); Reject(() => new EquipmentSkillResources(databases).Read(123), "Conflicting bundle identity is rejected.");
				Store(data, path: "wrong"); Reject(() => new EquipmentSkillResources(databases).Read(123), "Conflicting asset identity is rejected.");
				Store(data.Replace("\"EffectType\":1", "\"EffectType\":99", StringComparison.Ordinal));
				Reject(() => new EquipmentSkillResources(databases).Read(123), "Unknown effect type is rejected.");
				Store(data.Replace("\"EffectType\":1", "\"EffectType\":1,\"EffectType\":0", StringComparison.Ordinal));
				Reject(() => new EquipmentSkillResources(databases).Read(123), "Duplicate serialized properties are rejected.");
				var missing = JsonNode.Parse(data)!; missing.AsObject().Remove("KnockAnimationCurve"); Store(missing.ToJsonString());
				Reject(() => new EquipmentSkillResources(databases).Read(123), "Missing serialized curve is rejected.");
				Store(data.Replace("\"weightedMode\":0", "\"weightedMode\":1", StringComparison.Ordinal));
				Reject(() => new EquipmentSkillResources(databases).Read(123), "Unsupported weighted curve is rejected.");
				Store(data.Replace("\"m_PreInfinity\":2", "\"m_PreInfinity\":1", StringComparison.Ordinal));
				Reject(() => new EquipmentSkillResources(databases).Read(123), "Unsupported infinity mode is rejected.");
			}
			Execute("UPDATE prefab_meta SET value='10' WHERE key='schema_version'");
			Reject(() => { using var old = new ResourceDatabases(root, version); }, "Host requires an upgraded prefab schema.");
		}
		finally { Directory.Delete(root, true); }
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
		connection.Open(); return connection;
	}
}
