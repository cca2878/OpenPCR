using global::OpenPCR.PrefabExtractor;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AssetsTools.NET.Extra;
using Google.Protobuf;

namespace OpenPCR.PrefabExtractor;

internal static class Sources
{
	public static string[] Names => Table.Sources.Keys.ToArray();
	public static IEnumerable<string> Keys(string source, Resources resources, Database database)
	{
		IEnumerable<string> Match(string pattern, string prefix, string suffix) => resources.Names.Where(n => Regex.IsMatch(n, pattern, RegexOptions.CultureInvariant)).Select(n => n[prefix.Length..^suffix.Length]);
		return source switch
		{
			"unit_prefab" => Match(@"^all_battleunitprefab_\d+\.unity3d$", "all_battleunitprefab_", ".unity3d").OrderBy(int.Parse),
			"equipment_skill" => Match(@"^all_equipment_skill_\d+\.unity3d$", "all_equipment_skill_", ".unity3d").OrderBy(int.Parse),
			"spine" => Match(@"^spine_.+_chara_base\.cysp\.unity3d$", "spine_", "_chara_base.cysp.unity3d"),
			"unit_spine" => Match(@"^spine_sdnormal_.+\.unity3d$", "spine_sdnormal_", ".unity3d")
				.Concat(Match(@"^spine_sdshadow_.+\.unity3d$", "spine_sdshadow_", ".unity3d").Select(key => "shadow_" + key)),
			"mode_spine" => Match(@"^spine_sdmodechange_.+_1\.unity3d$", "spine_sdmodechange_", "_1.unity3d")
				.Concat(Match(@"^spine_sdshadowmodechange_.+_1\.unity3d$", "spine_sdshadowmodechange_", "_1.unity3d").Select(key => "shadow_" + key)),
			"skill_spine" => Match(@"^spine_skilleffect_.+\.unity3d$", "spine_skilleffect_", ".unity3d"),
			"battle_manager" => ["0"],
			"circle_effect" => ["a/all_effectprefab_3.unity3d"],
			"skill_effect" => resources.Names.Where(n => Regex.IsMatch(n, @"^all_(?:battleunit(?:prefab)?_\d+|fxsk_\d+|effectprefab_\w+)\.unity3d$", RegexOptions.CultureInvariant)).Select(n => "a/" + n),
			"cysp" => resources.Names.Where(n => Regex.IsMatch(n, @"^spine_.+_battle\.cysp\.unity3d$", RegexOptions.CultureInvariant)).Select(n => n[6..].Replace("_common_battle.cysp.unity3d", "", StringComparison.Ordinal).Replace("_battle.cysp.unity3d", "", StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal),
			_ => throw new ArgumentException("Unknown source: " + source)
		};
	}
	public static string[] BundleNames(string source, string key, Resources? resources) => source switch
	{
		"unit_prefab" => [$"all_battleunitprefab_{key}.unity3d"],
		"equipment_skill" => [$"all_equipment_skill_{key}.unity3d"],
		"spine" => [$"spine_{key}_chara_base.cysp.unity3d"],
		"unit_spine" => [$"spine_{UnitSpineIdentity(key).Kind}_{UnitSpineIdentity(key).Skin}.unity3d"],
		"mode_spine" => [$"spine_{ModeSpineIdentity(key).Kind}_{ModeSpineIdentity(key).Skin}_1.unity3d"],
		"skill_spine" => [$"spine_skilleffect_{key}.unity3d"],
		"cysp" => new[] { $"spine_{key}_battle.cysp.unity3d", $"spine_{key}_common_battle.cysp.unity3d" }.Where(n => resources!.Contains(n)).ToArray(),
		"battle_manager" => ["bdl_battlemanager.unity3d"],
		"skill_effect" or "circle_effect" => [key.StartsWith("a/", StringComparison.Ordinal) ? key[2..] : throw new ArgumentException("Expected a/ bundle key")],
		_ => throw new ArgumentException("Unknown source: " + source)
	};
	public static Rows Parse(string source, string key, Resources resources)
	{
		string[] names = BundleNames(source, key, resources);
		if (names.Length == 0) throw new InvalidDataException("No bundles for " + key);
		var rows = new Rows(source);
		if (source == "cysp") { AnimKitSources.Cysp(key, names, resources, rows); return rows; }
		byte[] bytes = resources.Fetch(names[0]);
		using var bundle = new UnityBundle(bytes, names[0]);
		switch (source)
		{
			case "unit_prefab":
				var message = UnitPrefabBuilder.Build(int.Parse(key, CultureInfo.InvariantCulture), bytes, bundle);
				rows.AddRow("unit_prefab", message.PrefabId, PrefabSerialization.Encode(message)); break;
			case "equipment_skill":
				int skillId = int.Parse(key, CultureInfo.InvariantCulture);
				if (skillId <= 0) throw new InvalidDataException("Equipment skill ID must be positive.");
				var equipment = bundle.Container.Single(pair => pair.Value.Type == AssetClassID.MonoBehaviour && pair.Value.ClassName == "ExSkillScriptable");
				if (equipment.Key != $"assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_{skillId}.asset")
					throw new InvalidDataException("Equipment skill asset identity differs.");
				foreach (string field in new[] { "KnockAnimationCurve", "KnockDownAnimationCurve", "EffectType" }) equipment.Value.Tree.Required(field);
				rows.AddRow("equipment_skill", skillId, "a/" + names[0], equipment.Key, Products.Equipment(Products.Json(Tree.Json(equipment.Value.Tree)))); break;
			case "skill_effect": SkillEffects(key, bundle, rows); break;
			case "circle_effect": Circles(key, bundle, rows); break;
			case "battle_manager": BattleManager(bundle, rows); break;
			case "unit_spine":
				var identity = UnitSpineIdentity(key);
				var asset = bundle.Container[$"assets/_elementsresources/resources/spine/{identity.Kind}/spine_{identity.Skin}/{identity.Skin}_skeletondata.asset"].Tree;
				foreach (string field in new[] { "skeletonJSON", "fromAnimation", "toAnimation", "duration", "defaultMix" }) asset.Required(field);
				rows.AddRow("spine_asset", names[0], key.StartsWith("shadow_", StringComparison.Ordinal) ? 2 : 1, key, Products.Mix(Products.Json(Tree.Json(asset)))); break;
			case "spine": AnimKitSources.Setup(key, bundle, rows); break;
			case "mode_spine": case "skill_spine": AnimKitSources.Standalone(source, key, names[0], bundle, rows); break;
			default: throw new ArgumentException(source);
		}
		return rows;
	}
	internal static (string Kind, string Skin) ModeSpineIdentity(string key)
		=> key.StartsWith("shadow_", StringComparison.Ordinal) ? ("sdshadowmodechange", key[7..]) : ("sdmodechange", key);
	private static (string Kind, string Skin) UnitSpineIdentity(string key)
		=> key.StartsWith("shadow_", StringComparison.Ordinal) ? ("sdshadow", key[7..]) : ("sdnormal", key);
	private static Dictionary<long, Tree> GameObjects(UnityBundle b) => b.OfType(AssetClassID.GameObject).ToDictionary(o => o.Id, o => o.Tree);
	private static Dictionary<long, Tree> Positions(UnityBundle b) => b.OfType(AssetClassID.Transform).ToDictionary(o => o.Tree.Path("m_GameObject"), o => o.Tree.Node("m_LocalPosition"));
	private static void SkillEffects(string key, UnityBundle bundle, Rows rows)
	{
		var objects = GameObjects(bundle); var positions = Positions(bundle);
		var behaviours = bundle.OfType(AssetClassID.MonoBehaviour).ToDictionary(o => o.Id);
		var particles = bundle.OfType(AssetClassID.ParticleSystem).ToDictionary(o => o.Id);
		var ignoreUbSkip = behaviours.Values.Where(obj => obj.ClassName == "IgnoreUbSkipEffect")
			.Select(obj => obj.Tree.Path("m_GameObject")).ToHashSet();
		var meshObjects = bundle.OfType(AssetClassID.SkinnedMeshRenderer).Select(obj => obj.Tree.Path("m_GameObject")).ToHashSet();
		if (meshObjects.Count != 0)
		{
			var transforms = bundle.OfType(AssetClassID.Transform).Concat(bundle.OfType(AssetClassID.RectTransform))
				.ToDictionary(obj => obj.Id, obj => obj.Tree);
			var parents = transforms.Values.ToDictionary(t => t.Path("m_GameObject"),
				t => t.Path("m_Father") == 0 ? 0L : transforms[t.Path("m_Father")].Path("m_GameObject"));
			meshObjects = MeshRoots(meshObjects, parents, go => objects[go].Bool("m_IsActive"));
		}
		var referencedParticles = new SortedSet<long>(); var tweeners = new SortedSet<long>(); var components = new List<EffectComponentRow>();
		static byte[] F64(double value) { var bytes = new byte[8]; System.Buffers.Binary.BinaryPrimitives.WriteDoubleLittleEndian(bytes, value); return bytes; }
		foreach (var obj in behaviours.Values)
		{
			var t = obj.Tree; bool boneTimeLine = obj.ClassName == "EffectBoneTimeLineData";
			if (!boneTimeLine && (!t.ContainsKey("isRepeat") || !t.ContainsKey("particle"))) continue;
			long go = t.Path("m_GameObject"); var gameObject = objects[go]; var position = positions[go];
			int index = gameObject.Nodes("m_Component").Select((c, i) => (c, i)).Single(c => c.c.Path("component") == obj.Id).i;
			if (boneTimeLine)
			{
				// SkillEffectCtrl reads it through GetComponent; recorded so the host fails on effects that carry it.
				components.Add(new EffectComponentRow(key, go, index, obj.ClassName!, gameObject.Text("m_Name"), false, 0, F64(position.Number("x")), F64(position.Number("y")), F64(position.Number("z")), Tree.Json(t)));
				continue;
			}
			foreach (string field in new[] { "TweenerList", "TweenRotList" })
				foreach (var pointer in t.Nodes(field))
				{
					if (pointer.Int("m_FileID") != 0) throw new InvalidDataException("External tweener PPtr requires serialized-file resolution");
					if (pointer.Long("m_PathID") != 0) tweeners.Add(pointer.Long("m_PathID"));
				}
			var particle = t.Node("particle");
			if (particle.Long("m_PathID") != 0)
			{
				if (particle.Int("m_FileID") != 0) throw new InvalidDataException("External particle PPtr requires serialized-file resolution");
				referencedParticles.Add(particle.Long("m_PathID"));
			}
			string className = obj.ClassName ?? throw new InvalidDataException("Effect component has a null script");
			components.Add(new EffectComponentRow(key, go, index, className, gameObject.Text("m_Name"), t.Bool("isRepeat"), particle.Long("m_PathID"), F64(position.Number("x")), F64(position.Number("y")), F64(position.Number("z")), Tree.Json(t)));
		}
		foreach (var row in EffectComponentRow.Effects(components, ignoreUbSkip, meshObjects)) rows.AddRow("effect", row);
		foreach (long id in referencedParticles) rows.AddRow("effect_particle", key, id, particles[id].Tree.Number("lengthInSec"));
		foreach (long id in tweeners) rows.AddRow("effect_tweener", key, id, behaviours[id].ClassName, Products.Tweener(Products.Json(Tree.Json(behaviours[id].Tree))));
		foreach (var (path, obj) in bundle.Container) rows.AddRow("effect_asset", key, path, obj.Id);
		rows.AddRow("effect_bundle", key);
	}

	// GetComponentInChildren always examines the receiver itself. An inactive child ends the
	// walk towards its ancestors, even if a renderer further down the hierarchy is active.
	internal static HashSet<long> MeshRoots(IEnumerable<long> renderers, IReadOnlyDictionary<long, long> parents, Func<long, bool> active)
	{
		var roots = new HashSet<long>();
		foreach (long renderer in renderers)
		{
			long current = renderer;
			while (current != 0 && roots.Add(current) && active(current))
				current = parents[current];
		}
		return roots;
	}

	private static void Circles(string key, UnityBundle bundle, Rows rows)
	{
		var objects = GameObjects(bundle); var positions = Positions(bundle); var behaviours = bundle.OfType(AssetClassID.MonoBehaviour).ToDictionary(o => o.Id);
		foreach (var obj in behaviours.Values.Where(o => o.ClassName == "CircleEffectController"))
		{
			var t = obj.Tree; string name = objects[t.Path("m_GameObject")].Text("m_Name");
			foreach (var (pointer, index) in t.Nodes("Children").Select((p, i) => (p, i)))
			{
				var child = behaviours[pointer.Long("m_PathID")].Tree;
				rows.AddRow("circle_effect_child", key, name, index, positions[child.Path("m_GameObject")].Number("x"), child.Number("StartPitch"));
			}
		}
	}
	private static void BattleManager(UnityBundle bundle, Rows rows)
	{
		var manager = bundle.OfType(AssetClassID.MonoBehaviour).Single(o => o.Tree.ContainsKey("energyStackRatioDamagedFront"));
		foreach (var (name, value) in manager.Tree.OrderBy(p => p.Key, StringComparer.Ordinal))
			if (!name.StartsWith("m_", StringComparison.Ordinal) && value is not (Tree or List<object?> or string or null)) rows.AddRow("battle_manager_field", name, Convert.ToDouble(value));
		long id = manager.Tree.Path("unitParentTransform"); var visited = new HashSet<long>();
		for (int depth = 0; id != 0; depth++)
		{
			if (!visited.Add(id) || depth >= 12) throw new InvalidDataException("Invalid BattleManager transform chain");
			var t = bundle.Objects.Single(o => o.File == manager.File && o.Id == id).Tree;
			string name = bundle.Objects.Single(o => o.File == manager.File && o.Id == t.Path("m_GameObject")).Tree.Text("m_Name");
			long father = t.Path("m_Father");
			rows.AddRow("battle_manager_transform", id, name, depth, t.Node("m_LocalScale").Number("x"), father == 0 ? null : father); id = father;
		}
	}
}
