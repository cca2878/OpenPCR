using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Elements;
using Elements.Battle.Core;
using OpenPCR.Growth;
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
		command.CommandText = "SELECT bundle,asset_path,data FROM equipment_skill WHERE skill_id=$id";
		command.Parameters.AddWithValue("$id", skillId);
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing authored equipment skill: " + id);
		if (reader.GetString(0) != $"a/all_equipment_skill_{skillId}.unity3d" ||
			reader.GetString(1) != $"assets/_elementsresources/resources/all/battle/equipmentskill/equipment_skill_{skillId}.asset")
			throw new InvalidDataException("Equipment skill resource identity differs.");
		using var document = JsonDocument.Parse(reader.GetString(2));
		JsonInputValidation.RejectDuplicateProperties(document.RootElement);
		if (reader.Read()) throw new InvalidDataException("Duplicate authored equipment skill: " + id);
		var source = document.RootElement;
		var asset = (ExSkillScriptable)RuntimeHelpers.GetUninitializedObject(typeof(ExSkillScriptable));
		asset.KnockAnimationCurve = Curve(source.GetProperty("KnockAnimationCurve"));
		asset.KnockDownAnimationCurve = Curve(source.GetProperty("KnockDownAnimationCurve"));
		asset.EffectType = (eEffectType)source.GetProperty("EffectType").GetInt32();
		if (!Enum.IsDefined(asset.EffectType)) throw new InvalidDataException("Unknown authored equipment effect type.");
		assets.Add(skillId, asset);
		return asset;
	}
	private static global::OpenPCR.Runtime.Api.AnimationCurve Curve(JsonElement source)
	{
		var curve = new Curve { PreInfinity = source.GetProperty("m_PreInfinity").GetInt32(), PostInfinity = source.GetProperty("m_PostInfinity").GetInt32(), RotationOrder = source.GetProperty("m_RotationOrder").GetInt32() };
		foreach (var key in source.GetProperty("m_Curve").EnumerateArray()) curve.Keys.Add(new CurveKey
		{
			Time = key.GetProperty("time").GetSingle(),
			Value = key.GetProperty("value").GetSingle(),
			InSlope = key.GetProperty("inSlope").GetSingle(),
			OutSlope = key.GetProperty("outSlope").GetSingle(),
			InWeight = key.GetProperty("inWeight").GetSingle(),
			OutWeight = key.GetProperty("outWeight").GetSingle(),
			WeightedMode = key.GetProperty("weightedMode").GetInt32()
		});
		return PrefabInputs.LoadCurve(curve);
	}
}
