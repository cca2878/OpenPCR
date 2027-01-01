using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Pcr.Prefab;

namespace OpenPCR.PrefabExtractor;

/// <summary>
/// Converts a schema 11 database to schema 12 inside the open transaction, from its rows alone. The products are
/// built by <see cref="Products"/> from the same JSON and protobuf the schema 11 host read.
/// </summary>
internal static class SchemaUpgrade
{
	private static readonly string[] Retired =
	[
		"prefab_tree", "spine_bone", "spine_bounding_box", "spine_bounding_box_vertex", "spine_pose_setup", "unit_spine_data",
		"mode_spine_animation", "mode_spine_pose", "mode_spine_setup", "mode_spine_data", "skill_spine_animation", "skill_spine_data", "skill_spine_timeline",
		"firearm_prefab", "battle_spine_transform", "cysp_animation", "cysp_event", "cysp_pose", "circle_effect_prefab", "circle_effect_child_v11",
		"skill_effect_component", "skill_effect_particle", "count_down_effect", "count_down_end_effect", "skill_effect_component_data",
		"skill_effect_tweener", "skill_effect_bundle", "skill_effect_asset", "equipment_skill_v11"
	];

	public static void From11(Database db)
	{
		// Same names, new columns.
		db.Execute("ALTER TABLE circle_effect_child RENAME TO circle_effect_child_v11");
		db.Execute("ALTER TABLE equipment_skill RENAME TO equipment_skill_v11");
		foreach (var table in Table.All) db.Execute(table.Ddl());
		Table T(string name) => Table.All.Single(t => t.Name == name);

		using (var command = db.Command("SELECT COUNT(*) FROM prefab_tree WHERE extract_status<>'ok'"))
			if ((long)command.ExecuteScalar()! != 0) throw new InvalidDataException("Schema 11 prefab_tree has rows that are not extracted.");
		db.Execute("INSERT INTO unit_prefab SELECT prefab_id, data FROM prefab_tree");

		db.Insert(T("skeleton"), Read(db, "SELECT skeleton_key, data FROM spine_pose_setup", r => new object?[] { 1, r.GetString(0), Products.Setup(Json(Unzip(r)), true) }));
		db.Insert(T("skeleton"), Read(db, "SELECT bundle, data FROM mode_spine_setup", r => new object?[] { 2, r.GetString(0), Products.Setup(Json(Unzip(r)), false) }));

		db.Insert(T("spine_asset"), Read(db, "SELECT skin_key, bundle, data FROM unit_spine_data", r => new object?[] { r.GetString(1), r.GetString(0).StartsWith("shadow_", StringComparison.Ordinal) ? 2 : 1, r.GetString(0), Products.Mix(Json(r.GetString(2))) }));
		db.Insert(T("spine_asset"), Read(db, "SELECT bundle, data FROM mode_spine_data", r => new object?[] { r.GetString(0), 3, null, Products.Mix(Json(r.GetString(1))) }));
		db.Insert(T("spine_asset"), Read(db, "SELECT bundle, data FROM skill_spine_data", r => new object?[] { r.GetString(0), 4, null, Products.Mix(Json(r.GetString(1))) }));

		foreach (string family in new[] { "cysp_animation a JOIN cysp_pose p", "mode_spine_animation a JOIN mode_spine_pose p" })
			db.Insert(T("animation"), Parallel(Read(db, "SELECT a.bundle, a.anim_name, a.anim_index, a.duration_sec, p.timelines FROM " + family + " ON a.bundle=p.bundle AND a.anim_name=p.anim_name",
				r => new object?[] { r.GetString(0), r.GetString(1), r.GetInt64(2), (byte[])r.GetValue(3), (byte[])r.GetValue(4) }), row =>
			{
				var v1 = SpineAnimationV1.Parser.ParseFrom(Zlib((byte[])row[4]!));
				if (v1.FormatVersion != 1) throw new InvalidDataException("Unsupported schema 11 spine animation format version: " + v1.FormatVersion);
				return [row[0], row[1], row[2], Packed(Products.Animation(v1.Timelines, Float64((byte[])row[3]!)))];
			}));
		db.Insert(T("animation"), Parallel(Read(db, "SELECT a.bundle, a.anim_name, a.anim_index, a.duration_sec, p.properties FROM skill_spine_animation a JOIN skill_spine_timeline p ON a.bundle=p.bundle AND a.anim_name=p.anim_name",
			r => new object?[] { r.GetString(0), r.GetString(1), r.GetInt64(2), (byte[])r.GetValue(3), (byte[])r.GetValue(4) }),
			row => [row[0], row[1], row[2], Packed(Products.EffectAnimation(Json(System.Text.Encoding.UTF8.GetString(Zlib((byte[])row[4]!))), Float64((byte[])row[3]!)))]));
		RequireAll(db, "cysp_animation", "cysp_pose"); RequireAll(db, "mode_spine_animation", "mode_spine_pose"); RequireAll(db, "skill_spine_animation", "skill_spine_timeline");

		var components = Read(db, "SELECT c.bundle, c.prefab_path_id, c.component_index, c.component_class, c.prefab_name, c.is_repeat, c.particle_path_id, c.root_position_x, c.root_position_y, c.root_position_z, d.data " +
			"FROM skill_effect_component c JOIN skill_effect_component_data d USING(bundle, prefab_path_id, component_index)",
			r => new EffectComponentRow(r.GetString(0), r.GetInt64(1), r.GetInt32(2), r.GetString(3), r.GetString(4), r.GetInt32(5) != 0, r.GetInt64(6), (byte[])r.GetValue(7), (byte[])r.GetValue(8), (byte[])r.GetValue(9), r.GetString(10))).ToList();
		using (var command = db.Command("SELECT COUNT(*) FROM skill_effect_component"))
			if ((long)command.ExecuteScalar()! != components.Count) throw new InvalidDataException("Schema 11 effect components without serialized data.");
		db.Insert(T("effect"), EffectComponentRow.Effects(components));
		db.Insert(T("effect_particle"), Read(db, "SELECT bundle, particle_path_id, duration FROM skill_effect_particle", r => new object?[] { r.GetString(0), r.GetInt64(1), (byte[])r.GetValue(2) }));
		db.Insert(T("effect_tweener"), Read(db, "SELECT bundle, component_path_id, component_class, data FROM skill_effect_tweener", r => new object?[] { r.GetString(0), r.GetInt64(1), r.GetString(2), Products.Tweener(Json(r.GetString(3))) }));
		db.Insert(T("effect_asset"), Read(db, "SELECT bundle, asset_path, prefab_path_id FROM skill_effect_asset", r => new object?[] { r.GetString(0), r.GetString(1), r.GetInt64(2) }));
		db.Insert(T("effect_bundle"), Read(db, "SELECT bundle FROM skill_effect_bundle", r => new object?[] { r.GetString(0) }));
		db.Insert(T("circle_effect_child"), Read(db, "SELECT bundle, prefab_name, child_index, local_position_x, start_pitch FROM circle_effect_child_v11", r => new object?[] { r.GetString(0), r.GetString(1), r.GetInt64(2), (byte[])r.GetValue(3), (byte[])r.GetValue(4) }));
		db.Insert(T("equipment_skill"), Read(db, "SELECT skill_id, bundle, asset_path, data FROM equipment_skill_v11", r => new object?[] { r.GetInt64(0), r.GetString(1), r.GetString(2), Products.Equipment(Json(r.GetString(3))) }));

		foreach (string name in Retired) db.Execute("DROP TABLE " + Table.Quote(name));
		// Provenance of what schema 12 no longer reads: the firearm source and the battle_spine_transform bundle.
		db.Execute("DELETE FROM source_bundle WHERE source='firearm' OR source='battle_manager' AND bundle='bdl_battlespinecontroller.unity3d'");
	}

	/// <summary>Converts and compresses rows on all cores; the result keeps the input order.</summary>
	private static List<object?[]> Parallel(List<object?[]> rows, Func<object?[], object?[]> convert) => rows.AsParallel().AsOrdered().Select(convert).ToList();
	private static PackedProto Packed(Google.Protobuf.IMessage message) => new(Lz4Proto.Pack(PrefabSerialization.Encode(message)));
	private static List<object?[]> Read(Database db, string sql, Func<Microsoft.Data.Sqlite.SqliteDataReader, object?[]> map) => Read<object?[]>(db, sql, map);
	private static List<T> Read<T>(Database db, string sql, Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map)
	{
		using var command = db.Command(sql); using var reader = command.ExecuteReader();
		var rows = new List<T>(); while (reader.Read()) rows.Add(map(reader));
		return rows;
	}
	private static void RequireAll(Database db, string animations, string timelines)
	{
		using var command = db.Command($"SELECT (SELECT COUNT(*) FROM {animations}), (SELECT COUNT(*) FROM {timelines}), (SELECT COUNT(*) FROM {animations} a JOIN {timelines} p ON a.bundle=p.bundle AND a.anim_name=p.anim_name)");
		using var reader = command.ExecuteReader(); reader.Read();
		if (reader.GetInt64(0) != reader.GetInt64(2) || reader.GetInt64(1) != reader.GetInt64(2)) throw new InvalidDataException("Schema 11 " + animations + " and " + timelines + " do not pair up.");
	}
	private static string Unzip(Microsoft.Data.Sqlite.SqliteDataReader r, int column = 1) => System.Text.Encoding.UTF8.GetString(Zlib((byte[])r.GetValue(column)));
	/// <summary>Schema 11 compressed columns are zlib streams (RFC 1950).</summary>
	private static byte[] Zlib(byte[] packed)
	{
		using var zlib = new System.IO.Compression.ZLibStream(new MemoryStream(packed), System.IO.Compression.CompressionMode.Decompress);
		using var output = new MemoryStream(); zlib.CopyTo(output); return output.ToArray();
	}
	private static JsonElement Json(string text) { using var document = JsonDocument.Parse(text); return document.RootElement.Clone(); }
	private static double Float64(byte[] bytes)
	{
		if (bytes.Length != 8) throw new InvalidDataException("Animation duration must be float64.");
		return BitConverter.ToDouble(bytes);
	}
}

/// <summary>One serialized effect component of a prefab, as extracted from its bundle.</summary>
internal sealed record EffectComponentRow(string Bundle, long PathId, int ComponentIndex, string ComponentClass, string Name, bool Repeat, long ParticlePathId,
	byte[] RootX, byte[] RootY, byte[] RootZ, string Data)
{
	/// <summary>
	/// One effect row per prefab: the fields of its first component, as SkillEffectResources reads them, the number of
	/// components, and whether any of them is a bone timeline the host rejects.
	/// </summary>
	public static IEnumerable<object?[]> Effects(IEnumerable<EffectComponentRow> components,
		IReadOnlySet<long>? ignoreUbSkip = null, IReadOnlySet<long>? meshRoots = null)
	{
		foreach (var prefab in components.GroupBy(c => (c.Bundle, c.PathId)).OrderBy(g => g.Key.Bundle, StringComparer.Ordinal).ThenBy(g => g.Key.PathId))
		{
			var ordered = prefab.OrderBy(c => c.ComponentIndex).ToList(); var first = ordered[0];
			if (ordered.Select(c => c.ComponentIndex).Distinct().Count() != ordered.Count) throw new InvalidDataException("Duplicate effect component index: " + first.Name);
			if (ordered.Any(c => c.Name != first.Name)) throw new InvalidDataException("Effect components disagree on the prefab name: " + first.Name);
			using var document = JsonDocument.Parse(first.Data);
			var data = Products.Component(first.ComponentClass, document.RootElement);
			// Schema 11 had no component presence data. Its converted rows stay v1 until sync reads the bundle.
			if (ignoreUbSkip != null && meshRoots != null)
			{
				data.FormatVersion = Products.EffectFormat;
				data.IgnoreUbSkip = ignoreUbSkip.Contains(first.PathId);
				data.HasSkinnedMesh = meshRoots.Contains(first.PathId);
			}
			yield return [first.Bundle, first.PathId, first.Name, first.ComponentClass, ordered.Count, first.Repeat ? 1 : 0, first.ParticlePathId, 0, null,
				first.RootX, first.RootY, first.RootZ, data, ordered.Any(c => c.ComponentClass == Products.BoneTimeLineClass) ? 1 : 0];
		}
	}
}
