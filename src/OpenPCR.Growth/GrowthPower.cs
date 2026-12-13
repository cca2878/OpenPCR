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

	private static double AddPowerSkill(double total, SkillLevelInfo skill, GrowthMasterData.Row coefficient, string prefix)
	{
		if (!SkillDefine.IsEvolutionSkill(skill.SkillId)) return total + skill.SkillLevel;
		total += skill.SkillLevel * DecimalDouble(coefficient.Float(prefix + "_evolution_slv_coefficient"));
		return total + coefficient.Int(prefix + "_evolution_coefficient");
	}

	// CalcUnitParameter accumulates in Int64, then adds the Int32 sum of the three EX contributions.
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

	private int PassiveSkillPower(ExtraEquipSlot slot)
	{
		int id = slot.ExEquipmentId;
		if (id == 0 && slot.SerialId != 0) id = InventoryEquipment(slot.SerialId).ExEquipmentId;
		return master.Find("ex_equipment_data", ("ex_equipment_id", id))?.Int("passive_skill_power") ?? 0;
	}
}
