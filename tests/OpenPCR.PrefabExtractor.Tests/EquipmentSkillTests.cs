using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using OpenPCR.PrefabExtractor;

internal static class EquipmentSkillTests
{
	internal static async Task Run(string scratch, Action<bool, string> check)
	{
		string root = Path.Combine(scratch, "equipment-upgrade"), path = OpenPCR.PrefabExtractor.Program.DatabasePath(root), manifest = Path.Combine(scratch, "equipment-manifest.db"), bundles = Path.Combine(scratch, "equipment-bundles");
		Directory.CreateDirectory(bundles); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		byte[] corrupt = [0, 1, 2, 3];
		string md5 = Convert.ToHexStringLower(MD5.HashData(corrupt));
		using (var connection = Open(manifest))
			Execute(connection, "CREATE TABLE manifest_entries(url TEXT,category TEXT,pool_key TEXT,md5 TEXT,size INTEGER,kind TEXT); " +
				$"INSERT INTO manifest_entries VALUES('a/all_equipment_skill_123.unity3d','AssetBundles/Android','abcd','{md5}',4,'asset')");
		using (var database = new Database(path))
		{
			var rows = new Rows("firearm"); rows.AddRow("firearm_prefab", -9007199254740993L, 100101, 1, 1.25, -0.0, 0, 0, 0, 0, 0, 0, 0, "retained");
			rows.Bundles.Add(new BundleEntry("old.unity3d", "", "", md5, 4)); database.Write("firearm", "100101", rows); database.Commit();
		}
		using (var connection = Open(path)) Execute(connection, "DROP TABLE equipment_skill; UPDATE prefab_meta SET value='10' WHERE key='schema_version'");
		using (var upgrade = new Database(path)) check(upgrade.Keys("prefab_meta", "value").Contains("11"), "Schema 10 upgrades in the extraction transaction.");
		using (var connection = Open(path))
		{
			check((string)Scalar(connection, "SELECT value FROM prefab_meta WHERE key='schema_version'") == "10", "Uncommitted schema upgrade rolls back metadata.");
			check((long)Scalar(connection, "SELECT count(*) FROM sqlite_master WHERE name='equipment_skill'") == 0, "Uncommitted schema upgrade rolls back the new table.");
		}
		byte[] original = SHA256.HashData(File.ReadAllBytes(path));
		string[] cli = ["sync", "--resources", root, "--manifest", manifest, "--bundles", bundles, "--source", "equipment_skill"];
		var resources = new Resources(manifest, bundles, null);
		check(Sources.Keys("equipment_skill", resources, null!).SequenceEqual(["123"]) && Sources.BundleNames("equipment_skill", "123", resources).Single() == "all_equipment_skill_123.unity3d", "Equipment skills use manifest-derived numeric source keys.");
		check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "Upgrade rejects missing equipment bundle.");
		check(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(original), "Failed equipment upgrade preserves the original database bytes.");
		File.WriteAllBytes(Path.Combine(bundles, "all_equipment_skill_123.unity3d"), [4, 3, 2, 1]);
		check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "Upgrade rejects mismatched bundle digest.");
		File.WriteAllBytes(Path.Combine(bundles, "all_equipment_skill_123.unity3d"), corrupt);
		check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "Upgrade rejects malformed equipment bundle.");
		check(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(original), "Malformed equipment upgrade preserves schema 10 and retained resources.");
		using (var database = new Database(path))
		{
			foreach (int id in new[] { 123, 999 })
			{
				var rows = new Rows("equipment_skill");
				rows.AddRow("equipment_skill", id, $"a/all_equipment_skill_{id}.unity3d", $"assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_{id}.asset", "{\"value\":-0.0}");
				rows.Bundles.Add(new BundleEntry($"all_equipment_skill_{id}.unity3d", "", "", md5, 4)); database.Write("equipment_skill", id.ToString(System.Globalization.CultureInfo.InvariantCulture), rows);
			}
			database.Commit();
		}
		File.Delete(Path.Combine(bundles, "all_equipment_skill_123.unity3d"));
		check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 0, "Unchanged equipment needs no bundle read; removed manifest keys are deleted.");
		using (var connection = Open(path))
		{
			check((string)Scalar(connection, "SELECT value FROM prefab_meta WHERE key='schema_version'") == "11", "Successful upgrade publishes schema 11.");
			check((string)Scalar(connection, "SELECT hex(duration) FROM firearm_prefab WHERE prefab_id=100101") == "0000000000000080" && (long)Scalar(connection, "SELECT prefab_path_id FROM firearm_prefab") == -9007199254740993L, "Upgrade retains old resource floating point bits and 64-bit identities.");
			check((long)Scalar(connection, "SELECT count(*) FROM source_bundle WHERE source='firearm' AND scope_key='100101'") == 1, "Upgrade retains unrelated source provenance.");
			check((long)Scalar(connection, "SELECT count(*) FROM equipment_skill") == 1 && (long)Scalar(connection, "SELECT count(*) FROM source_bundle WHERE source='equipment_skill'") == 1, "Equipment removal clears rows and provenance together.");
			check((string)Scalar(connection, "SELECT data FROM equipment_skill WHERE skill_id=123") == "{\"value\":-0.0}", "Equipment JSON keeps authored negative zero.");
		}
		string different = Path.Combine(scratch, "equipment-different.sqlite3"); File.Copy(path, different);
		using (var connection = Open(different)) Execute(connection, "UPDATE equipment_skill SET data='{\"value\":0}'");
		check(DatabaseComparison.Compare(different, path) == 1, "Database comparison includes equipment data and signed zero.");
		using (var connection = Open(manifest)) Execute(connection, "UPDATE manifest_entries SET url='a/unrelated.unity3d'");
		check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 0, "An equipment source removed entirely from the manifest updates successfully.");
		using (var connection = Open(path))
			check((long)Scalar(connection, "SELECT count(*) FROM equipment_skill") == 0 && (long)Scalar(connection, "SELECT count(*) FROM source_bundle WHERE source='equipment_skill'") == 0, "Removing the final equipment key clears its rows and provenance.");
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()); connection.Open(); return connection;
	}
	private static void Execute(SqliteConnection connection, string sql) { using var command = connection.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery(); }
	private static object Scalar(SqliteConnection connection, string sql) { using var command = connection.CreateCommand(); command.CommandText = sql; return command.ExecuteScalar()!; }
}
