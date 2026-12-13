using System;
using System.IO;
using Microsoft.Data.Sqlite;
using OpenPCR.Host;

/// <summary>Deployment mistakes are reported by what is wrong with the file, before any battle table is queried.</summary>
internal static class ResourceDeploymentTests
{
	internal static void Run(Action<bool, string> check)
	{
		string root = Path.Combine(Path.GetTempPath(), "openpcr-deployment-" + Guid.NewGuid());
		Directory.CreateDirectory(root);
		try
		{
			string Database(string name, string sql)
			{
				string path = Path.Combine(root, name);
				using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
				connection.Open(); using var command = connection.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery();
				return path;
			}
			string Rejection(string path)
			{
				try { using var connection = ResourceDatabases.OpenMaster(path); return ""; }
				catch (InvalidDataException exception) { return exception.Message; }
			}
			string restored = Database("restored.db", "CREATE TABLE unit_data(unit_id INTEGER); CREATE TABLE skill_data(skill_id INTEGER); CREATE TABLE enemy_parameter(enemy_id INTEGER)");
			check(Rejection(restored) == "", "A masterdata database with restored table names was rejected.");
			string hashed = Database("hashed.db", "CREATE TABLE v1_0123456789abcdef(a INTEGER); CREATE TABLE unit_data(unit_id INTEGER)");
			check(Rejection(hashed).Contains("restored", StringComparison.Ordinal) && Rejection(hashed).Contains(hashed, StringComparison.Ordinal), "A masterdata database without restored table names was not reported as such.");
			string opaque = Path.Combine(root, "opaque.db"); File.WriteAllText(opaque, new string('x', 4096));
			check(Rejection(opaque).Contains("not a plain SQLite database", StringComparison.Ordinal), "A file that is not SQLite was not reported as such.");
			check(Rejection(Path.Combine(root, "absent.db")).Contains("absent.db", StringComparison.Ordinal), "A missing masterdata database was reported without its path.");

			string prefab = Database("prefab.db", "CREATE TABLE unit_prefab(prefab_id INTEGER PRIMARY KEY,tree BLOB); INSERT INTO unit_prefab VALUES(100101,x'00')");
			using var trees = ResourceDatabases.Open(prefab);
			var inputs = new PrefabInputs(trees);
			check(inputs.HasTree(100101) && !inputs.HasTree(100201), "Unit prefab presence disagrees with the prefab database.");
			check(ResourceDatabases.MasterPath(root, "202611101034") == Path.Combine(root, "masterdata_202611101034.db")
				&& ResourceDatabases.PrefabPath(root, "202611101034") == Path.Combine(root, "prefab_202611101034.db"),
				"Versioned masterdata and prefab files live side by side under the resource root.");
			var v1 = new Pcr.Prefab.UnitPrefab { PrefabId = 100101, FormatVersion = 1, UnityVersion = "6000.0.58f2" };
			string v1Path = Database("v1.db", "CREATE TABLE unit_prefab(prefab_id INTEGER PRIMARY KEY,tree BLOB)");
			using (var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = v1Path, Pooling = false }.ToString()))
			{
				conn.Open(); using var cmd = conn.CreateCommand();
				cmd.CommandText = "INSERT INTO unit_prefab VALUES(100101,$tree)";
				cmd.Parameters.AddWithValue("$tree", Google.Protobuf.MessageExtensions.ToByteArray(v1));
				cmd.ExecuteNonQuery();
			}
			using var v1Open = ResourceDatabases.Open(v1Path);
			bool rejectedV1 = false;
			try { _ = new PrefabInputs(v1Open).ReadTree(100101); } catch (InvalidDataException) { rejectedV1 = true; }
			check(rejectedV1, "UnitPrefab payload format_version 1 must be rejected.");
		}
		finally { Directory.Delete(root, true); }
	}
}
