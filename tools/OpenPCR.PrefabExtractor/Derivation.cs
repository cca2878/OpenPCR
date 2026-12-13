using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Pcr.Prefab;

namespace OpenPCR.PrefabExtractor;

/// <summary>Products that depend on more than one source scope, recomputed after every run.</summary>
internal static class Derivation
{
	public static void Run(Database db)
	{
		RenumberBundles(db);
		UpdateParticles(db);
		var resolution = BuildResolution(db);
		BuildClosures(db, resolution);
	}

	/// <summary>Bundle IDs follow the ordinal order of the referenced names, so equal content gives equal IDs.</summary>
	private static void RenumberBundles(Database db)
	{
		var columns = Table.Sources.Values.SelectMany(t => t).DistinctBy(t => t.Name).SelectMany(t => t.Columns.Where(c => c.Kind == "bundle").Select(c => (t.Name, c.Name))).ToList();
		var used = new HashSet<long>();
		foreach (var (table, column) in columns)
		{
			using var command = db.Command($"SELECT DISTINCT {Table.Quote(column)} FROM {Table.Quote(table)}"); using var reader = command.ExecuteReader();
			while (reader.Read()) used.Add(reader.GetInt64(0));
		}
		var names = new List<(long Id, string Name)>();
		using (var command = db.Command("SELECT bundle_id, name FROM bundle"))
		using (var reader = command.ExecuteReader()) while (reader.Read()) names.Add((reader.GetInt64(0), reader.GetString(1)));
		var kept = names.Where(n => used.Contains(n.Id)).OrderBy(n => n.Name, StringComparer.Ordinal).Select((n, i) => (Old: n.Id, New: (long)i + 1, n.Name)).ToList();
		if (kept.Count == names.Count && kept.All(k => k.Old == k.New)) return;
		db.Execute("CREATE TEMP TABLE bundle_map(old INTEGER PRIMARY KEY, new INTEGER NOT NULL)");
		using (var insert = db.Command("INSERT INTO bundle_map VALUES($old,$new)"))
		{
			var o = insert.Parameters.Add("$old", Microsoft.Data.Sqlite.SqliteType.Integer); var n = insert.Parameters.Add("$new", Microsoft.Data.Sqlite.SqliteType.Integer);
			foreach (var k in kept) { o.Value = k.Old; n.Value = k.New; insert.ExecuteNonQuery(); }
		}
		// Through negative values, so no intermediate state repeats a key.
		foreach (var (table, column) in columns)
		{
			db.Execute($"UPDATE {Table.Quote(table)} SET {Table.Quote(column)} = -(SELECT new FROM bundle_map WHERE old={Table.Quote(table)}.{Table.Quote(column)})");
			db.Execute($"UPDATE {Table.Quote(table)} SET {Table.Quote(column)} = -{Table.Quote(column)}");
		}
		db.Execute("DELETE FROM bundle");
		using (var insert = db.Command("INSERT INTO bundle VALUES($id,$name)"))
		{
			var id = insert.Parameters.Add("$id", Microsoft.Data.Sqlite.SqliteType.Integer); var name = insert.Parameters.Add("$name", Microsoft.Data.Sqlite.SqliteType.Text);
			foreach (var k in kept) { id.Value = k.New; name.Value = k.Name; insert.ExecuteNonQuery(); }
		}
		db.Execute("DROP TABLE bundle_map");
	}

	/// <summary>
	/// The host looked particle lifetimes up by path ID across all bundles: none is missing (2), differing
	/// values are ambiguous (3), otherwise the single value (1). A component without a particle is 0.
	/// </summary>
	private static void UpdateParticles(Database db)
	{
		db.Execute("""
			UPDATE effect SET
			  particle_state = CASE
			    WHEN particle_path_id = 0 THEN 0
			    WHEN NOT EXISTS (SELECT 1 FROM effect_particle p WHERE p.particle_path_id = effect.particle_path_id) THEN 2
			    WHEN (SELECT COUNT(DISTINCT p.duration) FROM effect_particle p WHERE p.particle_path_id = effect.particle_path_id) > 1 THEN 3
			    ELSE 1 END,
			  particle_duration = CASE
			    WHEN particle_path_id <> 0 AND (SELECT COUNT(DISTINCT p.duration) FROM effect_particle p WHERE p.particle_path_id = effect.particle_path_id) = 1
			    THEN (SELECT p.duration FROM effect_particle p WHERE p.particle_path_id = effect.particle_path_id LIMIT 1)
			    ELSE NULL END
			""");
	}

	internal sealed record Effect(long BundleId, string Bundle, long PathId, string Name, string Class, long Count, long Repeat, long ParticleState, byte[]? Particle, byte[] X, byte[] Y, byte[] Z, byte[] Data, long BoneTimeline)
	{
		public bool SameRecord(Effect other) => PathId == other.PathId && Name == other.Name && Class == other.Class && Repeat == other.Repeat && ParticleState == other.ParticleState &&
			Equal(Particle, other.Particle) && X.AsSpan().SequenceEqual(other.X) && Y.AsSpan().SequenceEqual(other.Y) && Z.AsSpan().SequenceEqual(other.Z) && Data.AsSpan().SequenceEqual(other.Data) && BoneTimeline == other.BoneTimeline;
		private static bool Equal(byte[]? a, byte[]? b) => a is null ? b is null : b is not null && a.AsSpan().SequenceEqual(b);
	}

	/// <summary>
	/// A path ID in one bundle resolves there. In several bundles it resolves to the first bundle by name only when every
	/// bundle has a single component with the same record; otherwise it is ambiguous. This rejects at least everything the
	/// schema 11 host rejected.
	/// </summary>
	private static Dictionary<long, (EffectResolution State, long BundleId)> BuildResolution(Database db)
	{
		var effects = LoadEffects(db);
		var result = new Dictionary<long, (EffectResolution, long)>();
		foreach (var group in effects.Values.GroupBy(e => e.PathId))
		{
			var list = group.OrderBy(e => e.Bundle, StringComparer.Ordinal).ToList();
			bool resolved = list.Count == 1 || list.All(e => e.Count == 1 && e.SameRecord(list[0]));
			result[group.Key] = (resolved ? EffectResolution.Resolved : EffectResolution.Ambiguous, list[0].BundleId);
		}
		db.Execute("DELETE FROM effect_resolution");
		using var insert = db.Command("INSERT INTO effect_resolution VALUES($path,$bundle,$state)");
		var path = insert.Parameters.Add("$path", Microsoft.Data.Sqlite.SqliteType.Integer); var bundle = insert.Parameters.Add("$bundle", Microsoft.Data.Sqlite.SqliteType.Integer); var state = insert.Parameters.Add("$state", Microsoft.Data.Sqlite.SqliteType.Integer);
		foreach (var (id, (s, b)) in result.OrderBy(p => p.Key))
		{
			path.Value = id; state.Value = (int)s; bundle.Value = s == EffectResolution.Resolved ? b : DBNull.Value; insert.ExecuteNonQuery();
		}
		return result;
	}

	internal static Dictionary<(long BundleId, long PathId), Effect> LoadEffects(Database db)
	{
		var effects = new Dictionary<(long, long), Effect>();
		using var command = db.Command("SELECT e.bundle_id, b.name, e.path_id, e.name, e.component_class, e.component_count, e.repeat, e.particle_state, e.particle_duration, e.root_x, e.root_y, e.root_z, e.data, e.bone_timeline FROM effect e JOIN bundle b ON b.bundle_id = e.bundle_id");
		using var reader = command.ExecuteReader();
		while (reader.Read())
		{
			var e = new Effect(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2), reader.GetString(3), reader.GetString(4), reader.GetInt64(5), reader.GetInt64(6), reader.GetInt64(7),
				reader.IsDBNull(8) ? null : (byte[])reader.GetValue(8), (byte[])reader.GetValue(9), (byte[])reader.GetValue(10), (byte[])reader.GetValue(11), (byte[])reader.GetValue(12), reader.GetInt64(13));
			effects.Add((e.BundleId, e.PathId), e);
		}
		return effects;
	}

	/// <summary>Reachable effects and bone names of every prefab, following the pointers the host resolves as effect prefabs.</summary>
	private static void BuildClosures(Database db, Dictionary<long, (EffectResolution State, long BundleId)> resolution)
	{
		var effects = LoadEffects(db);
		var components = new Dictionary<(long, long), EffectComponent>();
		EffectComponent Component(Effect e)
		{
			if (!components.TryGetValue((e.BundleId, e.PathId), out var c)) components[(e.BundleId, e.PathId)] = c = EffectComponent.Parser.ParseFrom(e.Data);
			return c;
		}
		var trees = new List<(long Id, byte[] Tree)>();
		using (var command = db.Command("SELECT prefab_id, tree FROM unit_prefab ORDER BY prefab_id"))
		using (var reader = command.ExecuteReader()) while (reader.Read()) trees.Add((reader.GetInt64(0), (byte[])reader.GetValue(1)));
		db.Execute("DELETE FROM unit_prefab_closure");
		using var insert = db.Command("INSERT INTO unit_prefab_closure VALUES($id,$closure)");
		var idParameter = insert.Parameters.Add("$id", Microsoft.Data.Sqlite.SqliteType.Integer); var closureParameter = insert.Parameters.Add("$closure", Microsoft.Data.Sqlite.SqliteType.Blob);
		foreach (var (id, bytes) in trees)
		{
			var tree = UnitPrefab.Parser.ParseFrom(bytes);
			var names = new SortedSet<string>(StringComparer.Ordinal);
			var pointers = new List<long>();
			Walk(tree, names, pointers);
			var closure = new PrefabClosure { FormatVersion = 1 };
			var seen = new HashSet<(EffectReference, long, long)>();
			var queue = new Queue<(EffectReference Reference, long Scope, long PathId)>(pointers.Select(p => (EffectReference.Global, 0L, p)));
			while (queue.Count > 0)
			{
				var (reference, scope, pathId) = queue.Dequeue();
				if (!seen.Add((reference, scope, pathId))) continue;
				var entry = new ClosureEffect { PathId = pathId, Reference = reference, ScopeBundleId = checked((int)scope) };
				Effect? effect = null;
				if (reference == EffectReference.Global)
				{
					if (!resolution.TryGetValue(pathId, out var r)) entry.Resolution = EffectResolution.Missing;
					else if (r.State != EffectResolution.Resolved) entry.Resolution = r.State;
					else { entry.BundleId = checked((int)r.BundleId); effect = effects[(r.BundleId, pathId)]; }
				}
				else if (effects.TryGetValue((scope, pathId), out var scoped)) { entry.BundleId = checked((int)scope); effect = scoped; }
				else entry.Resolution = EffectResolution.Missing;
				closure.Effects.Add(entry);
				if (effect is null || effect.BoneTimeline != 0) continue;
				var component = Component(effect);
				// SkillEffectResources: count-down end effects resolve in the bundle (m_FileID 0) or globally; projectile and bone-follow
				// children resolve in the bundle, and an external one is rejected before resolution.
				if (component.CountDown is { } countDown)
					foreach (var record in countDown.CountEndEffectData)
						foreach (var pointer in new[] { record.Prefab, record.PrefabLeft })
							if (pointer is { PathId: not 0 }) queue.Enqueue(pointer.FileId == 0 ? (EffectReference.SameBundle, effect.BundleId, pointer.PathId) : (EffectReference.Global, 0, pointer.PathId));
				var local = new List<Pptr?>();
				if (component.SpineFireArm is { } arm) { local.AddRange(arm.WalkEffectPrefab); local.AddRange(arm.WalkEffectPrefabLeft); }
				if (component.SpineCowFireArm is { } cow) local.AddRange([cow.WalkEffectPrefab, cow.ReturnWalkEffectPrefab, cow.AttackEffectPrefab]);
				if (component.Normal is { } normal)
					foreach (var follow in normal.BoneFollowEffectPrefab)
					{
						local.Add(follow.Prefab); local.Add(follow.PrefabLeft);
						if (follow.TargetBoneName.Length != 0) names.Add(follow.TargetBoneName);
					}
				foreach (var pointer in local)
					if (pointer is { PathId: not 0, FileId: 0 }) queue.Enqueue((EffectReference.SameBundle, effect.BundleId, pointer.PathId));
			}
			closure.BoneNames.AddRange(names);
			idParameter.Value = id; closureParameter.Value = PrefabSerialization.Encode(closure); insert.ExecuteNonQuery();
		}
	}

	/// <summary>Bone names (string fields named *bone_name, as PrefabInputs collects them) and effect pointers of a prefab tree, in field order.</summary>
	private static void Walk(IMessage message, SortedSet<string> names, List<long> pointers)
	{
		if (message is Pptr pointer) { if (pointer.PathId != 0) pointers.Add(pointer.PathId); return; }
		foreach (var field in message.Descriptor.Fields.InFieldNumberOrder())
		{
			if (field.IsMap) throw new NotSupportedException("Map fields are outside the prefab closure scan: " + field.FullName);
			object value = field.Accessor.GetValue(message);
			var items = field.IsRepeated ? ((System.Collections.IEnumerable)value).Cast<object>() : [value];
			foreach (var item in items)
				if (item is IMessage child) Walk(child, names, pointers);
				else if (item is string text && field.FieldType == FieldType.String && field.Name.EndsWith("bone_name", StringComparison.Ordinal) && text.Length != 0) names.Add(text);
		}
	}
}
