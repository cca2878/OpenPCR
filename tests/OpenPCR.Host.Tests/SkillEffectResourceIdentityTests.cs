using System;
using System.IO;
using Microsoft.Data.Sqlite;
using OpenPCR.Host;

internal static class SkillEffectResourceIdentityTests
{
	internal static void Run(Action<bool, string> check)
	{
		string root = Path.Combine(Path.GetTempPath(), "openpcr-effect-identities-" + Guid.NewGuid());
		const string version = "200001010000";
		Directory.CreateDirectory(root);
		try
		{
			using (var master = Open(Path.Combine(root, "masterdata_" + version + ".db")))
			using (var command = master.CreateCommand()) { command.CommandText = "CREATE TABLE unit_data(unit_id INTEGER); CREATE TABLE skill_data(skill_id INTEGER); CREATE TABLE enemy_parameter(enemy_id INTEGER)"; command.ExecuteNonQuery(); }
			using (var prefab = Open(Path.Combine(root, "prefab_" + version + ".db")))
			{
				using var command = prefab.CreateCommand();
				command.CommandText = """
					CREATE TABLE prefab_meta(key TEXT PRIMARY KEY,value TEXT);
					INSERT INTO prefab_meta VALUES('schema_version','12'),('unity_version','6000.0.58f2'),('resource_version','200001010000');
					CREATE TABLE bundle(bundle_id INTEGER PRIMARY KEY,name TEXT);
					INSERT INTO bundle VALUES(1,'bundle-a'),(2,'bundle-b');
					CREATE TABLE effect(bundle_id INTEGER,path_id INTEGER,name TEXT,component_class TEXT,component_count INTEGER,repeat INTEGER,particle_path_id INTEGER,
					 particle_state INTEGER,particle_duration BLOB,root_x BLOB,root_y BLOB,root_z BLOB,data BLOB,bone_timeline INTEGER);
					INSERT INTO effect VALUES
					 (1,9,'legacy','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$legacy,0),
					 (1,1,'alpha','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (2,1,'beta','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$off,0),
					 (1,2,'shared','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (2,2,'shared','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (1,3,'unique','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (1,4,'conflict','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (2,5,'conflict','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (1,6,'missing-particle','SkillEffectCtrl',1,0,9,2,NULL,$zero,$zero,$zero,$on,0),
					 (2,7,'twice','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0),
					 (2,8,'twice','SkillEffectCtrl',1,0,0,0,NULL,$zero,$zero,$zero,$on,0);
					CREATE TABLE effect_resolution(path_id INTEGER PRIMARY KEY,bundle_id INTEGER,state INTEGER);
					INSERT INTO effect_resolution VALUES(1,NULL,1),(2,1,0),(3,1,0),(4,1,0),(5,2,0),(6,1,0),(7,2,0),(8,2,0);
					""";
				command.Parameters.AddWithValue("$zero", BitConverter.GetBytes(0d));
				command.Parameters.AddWithValue("$legacy", Google.Protobuf.MessageExtensions.ToByteArray(new Pcr.Prefab.EffectComponent { FormatVersion = 1, Enabled = 1 }));
				command.Parameters.AddWithValue("$on", Google.Protobuf.MessageExtensions.ToByteArray(new Pcr.Prefab.EffectComponent { FormatVersion = 2, Enabled = 1 }));
				command.Parameters.AddWithValue("$off", Google.Protobuf.MessageExtensions.ToByteArray(new Pcr.Prefab.EffectComponent { FormatVersion = 2, Enabled = 0 }));
				command.ExecuteNonQuery();
				Pcr.Prefab.ClosureEffect Effect(long path, Pcr.Prefab.EffectResolution resolution, int bundle) => new() { PathId = path, Reference = Pcr.Prefab.EffectReference.Global, Resolution = resolution, BundleId = bundle };
				var closures = new (int Prefab, Pcr.Prefab.PrefabClosure Closure)[]
				{
					(10, new() { FormatVersion = 1, Effects = { Effect(3, Pcr.Prefab.EffectResolution.Resolved, 1), Effect(1, Pcr.Prefab.EffectResolution.Ambiguous, 0), Effect(99, Pcr.Prefab.EffectResolution.Missing, 0) }, BoneNames = { "Head" } }),
					(20, new() { FormatVersion = 1, BoneNames = { "Head" } }),
					(30, new() { FormatVersion = 1, BoneNames = { "Tail" } })
				};
				using var closureCommand = prefab.CreateCommand();
				closureCommand.CommandText = "CREATE TABLE unit_prefab_closure(prefab_id INTEGER PRIMARY KEY,closure BLOB)"; closureCommand.ExecuteNonQuery();
				closureCommand.CommandText = "INSERT INTO unit_prefab_closure VALUES($id,$closure)";
				foreach (var (id, closure) in closures)
				{
					closureCommand.Parameters.Clear(); closureCommand.Parameters.AddWithValue("$id", id); closureCommand.Parameters.AddWithValue("$closure", Google.Protobuf.MessageExtensions.ToByteArray(closure));
					closureCommand.ExecuteNonQuery();
				}
			}
			using var databases = new ResourceDatabases(root, version);
			void Rejected(Action action, string expected, string message)
			{
				bool rejected = false;
				try { action(); } catch (InvalidDataException error) when (error.Message == expected) { rejected = true; }
				check(rejected, message);
			}
			void Ambiguous(Action action, string message) => Rejected(action, "Ambiguous authored effect identity: 1", message);
			Ambiguous(() => new SkillEffectResources(databases, BattlePrefabs.ForPrefabs(databases.Prefab, Array.Empty<int>())).Read(1), "An uncached global path ID must reject conflicting bundles.");
			var named = new SkillEffectResources(databases, BattlePrefabs.ForPrefabs(databases.Prefab, Array.Empty<int>()));
			Rejected(() => named.Read("legacy"), "Effect component legacy requires format 2, found 1. Run PrefabExtractor sync to refresh skill_effect bundles.",
				"Effects without an observed UB marker must require a new extraction.");
			var alpha = named.Read("alpha"); var beta = named.Read("beta");
			check(alpha.BundleId == 1 && alpha.Name == "alpha" && named.Enabled(alpha), "An explicit name must retain bundle A's resource and fields.");
			check(beta.BundleId == 2 && beta.Name == "beta" && !named.Enabled(beta), "An explicit name must retain bundle B's resource and fields.");
			Ambiguous(() => named.Read(1), "Name lookups must not suppress global path-ID ambiguity.");
			var child = new SkillEffectResources(databases, BattlePrefabs.ForPrefabs(databases.Prefab, Array.Empty<int>()));
			var childA = child.ReadChild(alpha, 1); var childB = child.ReadChild(beta, 1);
			check(childA.BundleId == 1 && childA.Name == "alpha" && child.Enabled(childA), "Child lookup must use the parent's bundle A.");
			check(childB.BundleId == 2 && childB.Name == "beta" && !child.Enabled(childB), "Child lookup must use the parent's bundle B.");
			check(ReferenceEquals(childA, child.ReadChild(alpha, 1)), "Bundle-scoped cache must preserve immutable resource identity.");
			Ambiguous(() => child.Read(1), "Child lookups must not suppress global path-ID ambiguity.");
			var reversed = new SkillEffectResources(databases, BattlePrefabs.ForPrefabs(databases.Prefab, Array.Empty<int>()));
			_ = reversed.ReadChild(beta, 1); _ = reversed.Read("alpha");
			Ambiguous(() => reversed.Read(1), "The global ambiguity result must not depend on which conflicting bundle was read first.");
			check(named.Read(2).Name == "shared", "Equivalent cross-bundle resources must retain the accepted global lookup behavior.");
			var unique = named.Read("unique");
			check(ReferenceEquals(unique, named.Read(3)), "Name and unambiguous global lookup must share a complete resource identity.");
			check(ReferenceEquals(unique, named.ReadChild(alpha, 3)), "Parent lookup may reuse the same bundle and path ID.");
			check(named.Read("shared").BundleId == 1, "A name in several bundles resolves to the lowest bundle when the records agree.");
			Rejected(() => named.Read("conflict"), "Ambiguous authored effect identity: conflict", "A name whose bundles hold different prefabs must be rejected.");
			Rejected(() => named.Read(6), "Missing particle duration: missing-particle", "An effect whose particle duration was not extracted must be rejected.");
			Rejected(() => named.Read("twice"), "Ambiguous authored effect identity: twice", "Two prefabs of one name in a bundle make the name ambiguous.");
			Rejected(() => named.Read(99), "Missing authored effect: 99", "An unextracted path ID must be rejected.");
			// A battle's prefab closures: tree pointers resolve as the extractor resolved them, and bone names are checked per battle.
			var battle = BattlePrefabs.ForPrefabs(databases.Prefab, new[] { 10 });
			var closed = new SkillEffectResources(databases, battle);
			check(battle.LogicBoneNames.SetEquals(new[] { "Head" }) && battle.RequireLogicBone("Head") == "Head" && battle.RequireLogicBone("") == "", "A battle keeps the bone names of its prefab closures.");
			Rejected(() => battle.RequireLogicBone("Tail"), "Bone name outside the battle's logic bone set: Tail", "A bone name of another prefab must be rejected.");
			check(ReferenceEquals(closed.Read(battle.TreeEffect(10, 3)), closed.Read(3)), "A resolved tree pointer reads the same effect as the global lookup.");
			Ambiguous(() => closed.Read(battle.TreeEffect(10, 1)), "An ambiguous tree pointer keeps the global lookup's rejection.");
			Rejected(() => closed.Read(battle.TreeEffect(10, 99)), "Missing authored effect: 99", "A missing tree pointer keeps the global lookup's rejection.");
			Rejected(() => battle.TreeEffect(10, 5), "Effect 5 is outside the closure of prefab 10.", "A pointer outside the prefab closure must be rejected.");
			bool notAdmitted = false; try { battle.TreeEffect(20, 3); } catch (InvalidOperationException) { notAdmitted = true; }
			check(notAdmitted, "A prefab must be admitted before its pointers resolve.");
			battle.Admit(20);
			Rejected(() => battle.Admit(30), "Prefab 30 is outside the battle's prefab set and reads bones the battle's skeletons do not keep: Tail", "A prefab bringing new bone names must be rejected.");
			Rejected(() => battle.Admit(40), "Missing prefab closure for prefab_id=40", "A prefab without a closure must be rejected.");
			check(BattlePrefabs.All(databases).LogicBoneNames.SetEquals(new[] { "Head", "Tail" }), "Every deployed closure contributes to the deployment set.");
		}
		finally { Directory.Delete(root, true); }
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
		connection.Open(); return connection;
	}
}
