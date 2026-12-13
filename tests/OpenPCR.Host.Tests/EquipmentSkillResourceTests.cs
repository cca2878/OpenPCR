using System;
using System.IO;
using Google.Protobuf;
using Elements.Battle.Core;
using Microsoft.Data.Sqlite;
using OpenPCR.Host;
using Pcr.Prefab;

internal static class EquipmentSkillResourceTests
{
	internal static void Run(Action<bool, string> check)
	{
		// Spaces, '#', '%' and non-ASCII characters in the root reach SQLite through its URI filename.
		string root = Path.Combine(Path.GetTempPath(), "openpcr equipment #%é-" + Guid.NewGuid());
		const string version = "200001010000";
		if (!OperatingSystem.IsWindows())
			check(ResourceDatabases.ImmutableUri("/r o#o%t/é.db") == "file:///r%20o%23o%25t/%C3%A9.db?immutable=1", "Resource paths become percent-encoded SQLite URIs with an empty authority.");
		Directory.CreateDirectory(root);
		try
		{
			using (var master = Open(Path.Combine(root, "masterdata_" + version + ".db")))
			using (var command = master.CreateCommand()) { command.CommandText = "CREATE TABLE unit_data(unit_id INTEGER); CREATE TABLE skill_data(skill_id INTEGER); CREATE TABLE enemy_parameter(enemy_id INTEGER)"; command.ExecuteNonQuery(); }
			using var prefab = Open(Path.Combine(root, "prefab_" + version + ".db"));
			void Execute(string sql) { using var command = prefab.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery(); }
			Execute("CREATE TABLE prefab_meta(key TEXT PRIMARY KEY,value TEXT); INSERT INTO prefab_meta VALUES('schema_version','12'),('unity_version','6000.0.58f2'),('resource_version','" + version + "'); " +
				"CREATE TABLE bundle(bundle_id INTEGER PRIMARY KEY,name TEXT); INSERT INTO bundle VALUES(1,'a/all_equipment_skill_123.unity3d'),(2,'wrong'); " +
				"CREATE TABLE equipment_skill(skill_id INTEGER PRIMARY KEY,bundle_id INTEGER,asset_path TEXT,data BLOB)");
			Curve Curve() => new() { PreInfinity = 2, PostInfinity = 2, RotationOrder = 4, Keys = { new CurveKey { Time = 0f, Value = 1.25f, InSlope = -0.0f } } };
			EquipmentSkill Data() => new() { FormatVersion = 1, KnockAnimationCurve = Curve(), KnockDownAnimationCurve = Curve(), EffectType = 1 };
			void Store(EquipmentSkill data, long bundle = 1, string path = "assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_123.asset")
			{
				using var command = prefab.CreateCommand(); command.CommandText = "INSERT OR REPLACE INTO equipment_skill VALUES(123,$bundle,$path,$data)";
				command.Parameters.AddWithValue("$bundle", bundle); command.Parameters.AddWithValue("$path", path); command.Parameters.AddWithValue("$data", data.ToByteArray()); command.ExecuteNonQuery();
			}
			void Reject(Action action, string message)
			{
				bool rejected = false;
				try { action(); } catch (Exception error) when (error is InvalidDataException or NotSupportedException) { rejected = true; }
				check(rejected, message);
			}
			// Deployed databases are opened immutable, so every changed row below is read by a newly opened deployment.
			global::Elements.ExSkillScriptable ReadNew() { using var fresh = new ResourceDatabases(root, version); return new EquipmentSkillResources(fresh).Read(123); }
			Store(Data());
			using (var databases = new ResourceDatabases(root, version))
			{
				var resources = new EquipmentSkillResources(databases);
				var skill = resources.Read(123);
				check(skill.EffectType == eEffectType.NONE && skill.KnockAnimationCurve.Evaluate(0) == 1.25f && skill.KnockDownAnimationCurve.Evaluate(0) == 1.25f, "Equipment curves and effect type load from SQLite without a sidecar.");
				check(ReferenceEquals(skill, resources.Read(123)), "Equipment skill identity is cached per session.");
				Reject(() => resources.Read(0), "Nonpositive equipment ID is rejected.");
				Reject(() => resources.Read((long)int.MaxValue + 1), "Out-of-range equipment ID is rejected.");
				Reject(() => resources.Read(999), "Missing equipment skill is rejected.");
			}
			{
				Store(Data(), 2); Reject(() => ReadNew(), "Conflicting bundle identity is rejected.");
				Store(Data(), path: "wrong"); Reject(() => ReadNew(), "Conflicting asset identity is rejected.");
				var data = Data(); data.EffectType = 99; Store(data);
				Reject(() => ReadNew(), "Unknown effect type is rejected.");
				data = Data(); data.FormatVersion = 2; Store(data);
				Reject(() => ReadNew(), "Unsupported product format is rejected.");
				data = Data(); data.KnockAnimationCurve = null; Store(data);
				Reject(() => ReadNew(), "Missing serialized curve is rejected.");
				data = Data(); data.KnockAnimationCurve.Keys[0].WeightedMode = 1; Store(data);
				Reject(() => ReadNew(), "Unsupported weighted curve is rejected.");
				data = Data(); data.KnockAnimationCurve.PreInfinity = 1; Store(data);
				Reject(() => ReadNew(), "Unsupported infinity mode is rejected.");
			}
			Execute("UPDATE prefab_meta SET value='11' WHERE key='schema_version'");
			Reject(() => { using var old = new ResourceDatabases(root, version); }, "Host requires an upgraded prefab schema.");
			Execute("UPDATE prefab_meta SET value='12' WHERE key='schema_version'; UPDATE prefab_meta SET value='200001010001' WHERE key='resource_version'");
			Reject(() => { using var mismatch = new ResourceDatabases(root, version); }, "Host requires prefab resource_version to match masterdata version.");
			Execute("UPDATE prefab_meta SET value='" + version + "' WHERE key='resource_version'; PRAGMA journal_mode=WAL");
			bool wal = false;
			try { using var logged = new ResourceDatabases(root, version); }
			catch (InvalidDataException error) when (error.Message.StartsWith("Resource database uses WAL journaling", StringComparison.Ordinal)) { wal = true; }
			check(wal, "A WAL database is rejected instead of being read without its log.");
		}
		finally { Directory.Delete(root, true); }
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
		connection.Open(); return connection;
	}
}
