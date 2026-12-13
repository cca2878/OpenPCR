using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle.Core;
using Pcr.Prefab;

namespace OpenPCR.Host;

/// <summary>Authored equipment skill scriptables from the explicitly deployed prefab database.</summary>
internal sealed class EquipmentSkillResources
{
	private readonly ResourceDatabases databases;
	private readonly Dictionary<int, ExSkillScriptable> assets = new();
	internal EquipmentSkillResources(ResourceDatabases databases) { this.databases = databases; }
	internal ExSkillScriptable Read(long id)
	{
		if (id is <= 0 or > int.MaxValue) throw new InvalidDataException("Invalid equipment skill ID: " + id);
		int skillId = (int)id;
		if (assets.TryGetValue(skillId, out var cached)) return cached;
		using var command = databases.Prefab.CreateCommand();
		command.CommandText = "SELECT b.name,e.asset_path,e.data FROM equipment_skill e JOIN bundle b ON b.bundle_id=e.bundle_id WHERE e.skill_id=$id";
		command.Parameters.AddWithValue("$id", skillId);
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing authored equipment skill: " + id);
		if (reader.GetString(0) != $"a/all_equipment_skill_{skillId}.unity3d" ||
			reader.GetString(1) != $"assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_{skillId}.asset")
			throw new InvalidDataException("Equipment skill resource identity differs.");
		var source = EquipmentSkill.Parser.ParseFrom((byte[])reader.GetValue(2));
		if (source.FormatVersion != 1) throw new InvalidDataException("Unsupported equipment skill format version: " + source.FormatVersion);
		if (reader.Read()) throw new InvalidDataException("Duplicate authored equipment skill: " + id);
		var asset = (ExSkillScriptable)RuntimeHelpers.GetUninitializedObject(typeof(ExSkillScriptable));
		asset.KnockAnimationCurve = PrefabInputs.LoadCurve(source.KnockAnimationCurve ?? throw new InvalidDataException("Missing authored knock animation curve."));
		asset.KnockDownAnimationCurve = PrefabInputs.LoadCurve(source.KnockDownAnimationCurve ?? throw new InvalidDataException("Missing authored knock-down animation curve."));
		asset.EffectType = (eEffectType)source.EffectType;
		if (!Enum.IsDefined(asset.EffectType)) throw new InvalidDataException("Unknown authored equipment effect type.");
		assets.Add(skillId, asset);
		return asset;
	}
}
