using System;
using System.IO;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	internal int CalculateCharacterPower(int unitId)
	{
		var unit = PrepareOwnedGrowth(unitId);
		return CalcOverall(unit, Rarity(unit));
	}

	[global::OpenPCR.Migration("bcd05c1b-7218-4f2b-9ba0-e3cdc9745116")]
	[global::OpenPCR.Migration("55a4cbf3-613e-4694-8cc2-39851636e7ab")]
	[global::OpenPCR.Migration("6b7f2d51-eada-4812-bbde-b9d8009377fc")]
	[global::OpenPCR.Migration("36199400-9adb-42d6-9866-83c119c17cf7")]
	[global::OpenPCR.Migration("539fd403-7514-41e9-9ba5-fe5dd8c0da5f")]
	private int CalcOverall(UnitData unit, int rarity)
	{
		var coefficient = master.Require("unit_status_coefficient", ("coefficient_id", 1));
		double power = 0;
		for (int type = 1; type <= 17; type++)
			power += PowerParameter(unit, rarity, type) * DecimalDouble(coefficient.Float(Columns[type - 1] + "_coefficient"));

		double skills = 0;
		foreach (var ub in unit.UnionBurst)
			skills = AddPowerSkill(skills, ub, coefficient, "ub");
		for (int i = 0; i < unit.MainSkill.Count; i++)
			skills = AddPowerSkill(skills, unit.MainSkill[i], coefficient, i == 1 ? "skill2" : "skill1");
		foreach (var ex in unit.ExSkill)
		{
			skills += ex.SkillLevel;
			if (rarity >= 5 && ex.SkillLevel >= 1) skills += coefficient.Int("exskill_evolution_coefficient");
		}
		foreach (var free in unit.FreeSkill) skills += free.SkillLevel;
		power += skills * DecimalDouble(coefficient.Float("skill_lv_coefficient"));
		if (unit.ExEquipSlot is { } slots)
			foreach (var slot in slots) power += PassiveSkillPower(slot);
		return round(Math.Pow(power, DecimalDouble(coefficient.Float("overall_coefficient"))));
	}

	[global::OpenPCR.Migration("eb72e2fe-6dfd-4281-8381-be6c15e39c62")]
	[global::OpenPCR.Migration("d3c7d437-bd2d-43a9-b012-9377482f2dca")]
	[global::OpenPCR.Migration("5a3b6d39-d102-4acc-a2c0-6f4ac9c45d1e")]
	[global::OpenPCR.Migration("f8240d2e-aa10-4596-a940-33575a5e139b")]
	private static double AddPowerSkill(double total, SkillLevelInfo skill, GrowthMasterData.Row coefficient, string prefix)
	{
		var evolution = SkillDefine.CalcEvolutionSkillType(skill.SkillId);
		if (prefix != "ub" && evolution == SkillDefine.eSkillEvolutionType.REVOLUTION)
			throw new OutOfBoundaryException("Power for a specialized main skill");
		if (evolution != SkillDefine.eSkillEvolutionType.EVOLUTION) return total + skill.SkillLevel;
		total += skill.SkillLevel * DecimalDouble(coefficient.Float(prefix + "_evolution_slv_coefficient"));
		return total + coefficient.Int(prefix + "_evolution_coefficient");
	}

	// CalcUnitParameter accumulates in Int64, then adds the Int32 sum of the three EX contributions.
	[global::OpenPCR.Migration("cd677a24-43bf-4a7e-8b93-6924104f9dbc")]
	[global::OpenPCR.Migration("63b57067-58db-4858-965b-250488c55dee")]
	private long PowerParameter(UnitData unit, int rarity, int type)
	{
		long value = CalcUnitBaseParameter(type, unit.Id, unit.UnitLevel, rarity, (int)unit.PromotionLevel);
		value += ReadStatus(unit.UnitParam.EquipParam, type);
		if (unit.BonusParam is not null) value += ReadStatus(unit.BonusParam, type, true);
		value += HighRarityParameter(unit, type);
		var slots = unit.ExEquipSlot;
		if (slots is null || slots.Count == 0) return value;
		if (slots.Count < 3) throw new InvalidDataException($"Character {unit.Id} requires all three EX slots or an empty list.");
		int addition = 0;
		for (int i = 0; i < 3; i++)
		{
			int amount = PowerEquipmentParam(slots[i], type);
			if (type <= 7) amount = NativeNumeric.ToInt32(Math.Ceiling((double)unchecked(value * amount) / 10000.0));
			addition = unchecked(addition + amount);
		}
		return unchecked(value + addition);
	}

	// The static UnitUtility path branches on the presence of sub-statuses for direct-ID equipment.
	[global::OpenPCR.Migration("05876820-7fe3-4bca-a232-e2ce3c260459")]
	private int PowerEquipmentParam(ExtraEquipSlot slot, int type)
	{
		if (slot.SerialId != 0) return InventoryEquipmentParam(slot.SerialId, type);
		if (slot.ExEquipmentId == 0) return 0;
		var row = master.Find("ex_equipment_data", ("ex_equipment_id", slot.ExEquipmentId));
		if (row is null) return 0;
		if (slot.SubStatus is not { Count: > 0 })
			return GetExEquipmentIntValue(row, type, CalcExtraEquipEnhanceLv(row.Int("rarity"), slot.EnhancementPt));
		int value = GetExEquipmentIntValue(row, type, 0);
		foreach (var sub in slot.SubStatus)
		{
			if (sub.Status != type) continue;
			int group = master.Require("ex_equipment_sub_status_group", ("ex_equipment_id", slot.ExEquipmentId)).Int("group_id");
			value = unchecked(value + SubValue(group, type, sub.Step));
		}
		return value;
	}

	[global::OpenPCR.Migration("122e31ac-c460-4032-8114-cc48200ea410")]
	private int PassiveSkillPower(ExtraEquipSlot slot)
	{
		int id = slot.ExEquipmentId;
		if (id == 0 && slot.SerialId != 0) id = InventoryEquipment(slot.SerialId).ExEquipmentId;
		return master.Find("ex_equipment_data", ("ex_equipment_id", id))?.Int("passive_skill_power") ?? 0;
	}
}
