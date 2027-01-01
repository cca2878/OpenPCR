using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Elements;
using Microsoft.Data.Sqlite;
using OpenPCR.BattleInputs;
using OpenPCR.Growth;

/// <summary>Operand order, precision and table fallbacks of the growth formulas on synthetic masterdata.</summary>
internal static class GrowthFormulaTests
{
	private const string Version = "200001010000";
	private const int UnitId = 100101, EquipmentId = 130011, Dodge = 8;
	// 2^60 is exact in Single and Double, and swallows a small addend.
	private const double Large = 1152921504606846976d;

	internal static int Run()
	{
		int assertions = 0;
		void Check<T>(T actual, T expected, string message)
		{
			assertions++;
			if (!EqualityComparer<T>.Default.Equals(actual, expected)) throw new Exception($"{message} Expected {expected}, got {actual}.");
		}

		using (var fixture = new Fixture())
		{
			fixture.Table("labyrinth_difficulty_data", "difficulty");
			fixture.Row("labyrinth_difficulty_data", ("difficulty", 1));
			fixture.Table("labyrinth_difficulty_enemy_data", ["difficulty", "exec_timing_2", .. Enumerable.Range(1, 5).Select(i => "enemy_id_" + i)]);
			fixture.Row("labyrinth_difficulty_enemy_data", ("difficulty", 1), ("enemy_id_2", 9001), ("exec_timing_2", 257));
			fixture.Table("unit_role_data", "unit_id", "unit_role_id");
			fixture.Row("unit_role_data", ("unit_id", UnitId), ("unit_role_id", 257));
			fixture.Table("unit_talent", "unit_id", "talent_id");
			foreach (int talent in new[] { 1, 2, 1 }) fixture.Row("unit_talent", ("unit_id", UnitId), ("talent_id", talent));
			fixture.Table("labyrinth_relic", "relic_id", "relic_mark_id", "relic_mark_count", "effect_group_id");
			fixture.Row("labyrinth_relic", ("relic_id", 1), ("effect_group_id", 1), ("relic_mark_id", 1), ("relic_mark_count", 2));
			fixture.Table("labyrinth_relic_effect_group", ["effect_group_id", .. Enumerable.Range(1, 5).Select(i => "effect_id_" + i)]);
			fixture.Row("labyrinth_relic_effect_group", ("effect_group_id", 1), ("effect_id_1", 1), ("effect_id_2", 2), ("effect_id_3", 3), ("effect_id_5", 4));
			fixture.Table("labyrinth_relic_effect", "effect_id", "effect_type", "effect_value_1", "effect_value_2", "effect_value_3", "effect_value_4");
			foreach (int id in new[] { 1, 2 })
				fixture.Row("labyrinth_relic_effect", ("effect_id", id), ("effect_type", 14), ("effect_value_1", 2), ("effect_value_2", 1500000000));
			fixture.Row("labyrinth_relic_effect", ("effect_id", 3), ("effect_type", 14), ("effect_value_1", 4), ("effect_value_2", 1500000000), ("effect_value_3", 30), ("effect_value_4", 2));
			fixture.Row("labyrinth_relic_effect", ("effect_id", 4), ("effect_type", 1));
			fixture.Table("labyrinth_relic_mark_effect", "relic_mark_id", "trigger_count", "effect_group_id");
			foreach (int threshold in new[] { 2, 1, 3 }) fixture.Row("labyrinth_relic_mark_effect", ("relic_mark_id", 1), ("trigger_count", threshold), ("effect_group_id", 100 + threshold));
			fixture.Table("skill_action", "action_type");
			fixture.Table("labyrinth_enhance_node", "node_id", "effect_id");
			fixture.Table("labyrinth_enhance_data", "effect_id", "effect_type", "effect_value_1");
			fixture.Row("labyrinth_enhance_data", ("effect_id", 1), ("effect_type", 2), ("effect_value_1", 1500000000));
			foreach (int id in new[] { 1, 2 }) fixture.Row("labyrinth_enhance_node", ("node_id", id), ("effect_id", 1));
			using var growth = fixture.Calculator();
			var mode = growth.PrepareLabyrinthMode(new(1, 3, [new(UnitId, 1)], [new(1, 0, 0)], [1, 2]));
			Check((mode.Runtime.DifficultyEnemies.Single(), mode.Runtime.DifficultyTimings.Single()), (9001, 1), "Only nonzero difficulty enemies contribute their Byte timing.");
			Check((mode.Runtime.TargetValue(1), mode.Runtime.TargetValue(11), mode.Runtime.TargetValue(21), mode.Runtime.TargetValue(22)), (1, 1, 1, 1), "Each owned unit counts once per matching role and talent.");
			Check(mode.Runtime.ActiveEffectGroups.Count, 0, "Disabled relics cannot trigger active groups.");
			Check((mode.Runtime.TargetValue(101), string.Join(" ", mode.Runtime.MarkEffectGroups)), (2, "102 101"), "All owned relics contribute marks in table order, including matching thresholds.");
			var enabled = growth.PrepareLabyrinthMode(new(1, 3, [], [new(1, 0, 1)], []));
			Check(enabled.Runtime.ActiveEffectGroups.Single(), 1, "An enabled relic can have a battle effect after an empty slot.");
			Check(mode.Reinforcement[eParamType.TALENT_BONUS], 3000000000L, "Labyrinth node values must accumulate in Int64.");
			Check(mode.RelicPassive[(eParamType)2], 3000000000L, "Labyrinth passive sums must accumulate in Int64.");
			Check(mode.RelicPassive[(eParamType)4], (long)unchecked(1500000000 * 2), "A capped relic product must wrap in Int32 before sign-extension.");
		}

		using (var fixture = new Fixture())
		{
			fixture.Row("unit_promotion_status", ("unit_id", UnitId), ("promotion_level", 2), ("dodge", 16777217d));
			fixture.Row("unit_promotion_status", ("unit_id", UnitId), ("promotion_level", 3), ("dodge", Large));
			fixture.Row("unit_rarity", ("unit_id", UnitId), ("rarity", 1), ("dodge", 5d), ("dodge_growth", 0d));
			fixture.Row("unit_rarity", ("unit_id", UnitId), ("rarity", 2), ("dodge", 5d), ("dodge_growth", -Large));
			var growth = fixture.Calculator();
			Check(growth.CalcUnitBaseParameter(Dodge, UnitId, 1, 1, 2), 16777221, "Promotion status must be read as Single.");
			Check(growth.calcUnitBaseParameterWithoutPromotionBonusRank(Dodge, UnitId, 1, 1, 2), 16777221, "Damaged-energy promotion status must be read as Single.");
			Check(growth.CalcUnitBaseParameter(Dodge, UnitId, 1, 2, 3), 0, "Level growth and initial value must be added before promotion status.");
			Check(growth.calcUnitBaseParameterWithoutPromotionBonusRank(Dodge, UnitId, 1, 2, 3), 0, "Damaged-energy parameters must use the same addition order.");
			Check(new PreparedGrowthCurve(Large, -Large, 5, 0, 0).At(1), 0, "Summon curves must use the same addition order.");
		}

		using (var fixture = new Fixture())
		{
			fixture.Row("unique_equipment_data", ("equipment_id", EquipmentId), ("dodge", 100.75d));
			fixture.Row("unique_equip_enhance_rate", ("equipment_id", EquipmentId), ("min_lv", 2), ("max_lv", 10), ("dodge", 7d));
			fixture.Row("unique_equip_enhance_rate", ("equipment_id", EquipmentId), ("min_lv", 11), ("max_lv", -1), ("dodge", 9d));
			fixture.Row("unique_equipment_enhance_rate", ("equipment_id", EquipmentId), ("dodge", 20d));
			var growth = fixture.Calculator();
			int Equipment(int level) => growth.CalcEquipParameter(Dodge, Raw(new RawEquipSlot(EquipmentId, true, level)).ToNative());
			Check(Equipment(0), 81, "The fallback rate uses offset -1 and the untruncated unique equipment value.");
			Check(Equipment(1), 100, "A segmented rate starts one level before min_lv and truncates the base value.");
			Check(Equipment(3), 114, "A matched segment must not use the fallback table.");
			Check(Equipment(11), 172, "Later segments must include the completed earlier segments.");
			fixture.Row("equipment_data", ("equipment_id", EquipmentId), ("promotion_level", 1), ("dodge", 9.75d));
			using var overlapping = fixture.Calculator();
			Check(overlapping.CalcEquipParameter(Dodge, Raw(new RawEquipSlot(EquipmentId, true, 1)).ToNative()), 9, "The segmented lookup prefers ordinary equipment on an ID collision.");
		}

		using (var fixture = new Fixture())
		{
			fixture.Row("unlock_rarity_6", ("unit_id", UnitId), ("slot_id", 1), ("unlock_level", 1), ("hp", 1500000000));
			fixture.Row("unlock_rarity_6", ("unit_id", UnitId), ("slot_id", 2), ("unlock_level", 1), ("hp", 1000000000));
			fixture.Row("unlock_rarity_6", ("unit_id", UnitId), ("slot_id", 3), ("unlock_level", 0), ("hp", 7));
			var unit = Raw();
			var native = unit.ToNative();
			var baseParam = new StatusParam(); baseParam.SetHp(3000000000L);
			var parameter = new UnitParam(); parameter.SetBaseParam(baseParam); parameter.SetEquipParam(new StatusParam());
			native.SetUnitParam(parameter);
			Check(fixture.Calculator().GetTotalParam(native, 1), 3000000000L + unchecked(1500000000 + 1000000000 + 7),
				"Unlock slots must be summed in Int32, including a level 0 row, before widening to the Int64 HP.");
			var wide = (unit with { UnlockRarity6 = new(1, 257, 256, 256, 0, 0, 0) }).ToNative();
			wide.SetUnitParam(parameter);
			Check(fixture.Calculator().GetTotalParam(wide, 1), 4500000007L, "Unlock levels must be looked up as a byte.");
		}
		using (var fixture = new Fixture())
		{
			fixture.Table("unit_data", "unit_id", "prefab_id"); fixture.Row("unit_data", ("unit_id", UnitId), ("prefab_id", UnitId));
			fixture.Table("unit_skill_data", ["unit_id", "union_burst", "union_burst_evolution", "main_skill_evolution_1", "main_skill_evolution_2", "ex_skill_evolution_1", .. Enumerable.Range(1, 10).Select(i => "main_skill_" + i), .. Enumerable.Range(1, 5).Select(i => "ex_skill_" + i)]);
			fixture.Row("unit_skill_data", ("unit_id", UnitId), ("union_burst", 1), ("main_skill_1", 2), ("main_skill_2", 3), ("main_skill_evolution_1", 12), ("main_skill_evolution_2", 13), ("ex_skill_1", 501), ("ex_skill_evolution_1", 511));
			fixture.Table("unit_promotion", ["unit_id", "promotion_level", .. Enumerable.Range(1, 6).Select(i => "equip_slot_" + i)]);
			fixture.Row("unit_promotion", ("unit_id", UnitId), ("promotion_level", 1), ("equip_slot_1", 104001), ("equip_slot_2", 103001), ("equip_slot_3", 999999), ("equip_slot_4", 199998));
			fixture.Row("unit_promotion_status", ("unit_id", UnitId), ("promotion_level", 1)); fixture.Row("unit_rarity", ("unit_id", UnitId), ("rarity", 5));
			fixture.Row("equipment_data", ("equipment_id", 104001), ("promotion_level", 4)); fixture.Row("equipment_data", ("equipment_id", 103001), ("promotion_level", 3));
			fixture.Row("equipment_data", ("equipment_id", 999999), ("promotion_level", 4));
			fixture.Table("equipment_enhance_data", "promotion_level", "equipment_enhance_level", "total_point");
			foreach (var (promotion, level, point) in new[] { (2, 1, 20), (3, 1, 30), (3, 3, 160), (4, 3, 300), (4, 5, 1200) })
				fixture.Row("equipment_enhance_data", ("promotion_level", promotion), ("equipment_enhance_level", level), ("total_point", point));
			fixture.Table("unit_unique_equipment", "unit_id", "equip_slot", "equip_id");
			fixture.Row("unit_unique_equipment", ("unit_id", UnitId), ("equip_slot", 1), ("equip_id", EquipmentId)); fixture.Row("unit_unique_equipment", ("unit_id", UnitId), ("equip_slot", 2), ("equip_id", EquipmentId + 1));
			fixture.Table("unique_equipment_enhance_data", "equip_slot", "enhance_level", "total_point"); fixture.Row("unique_equipment_enhance_data", ("equip_slot", 1), ("enhance_level", 30), ("total_point", 100));
			UnitData Support(params RawSupportEquipSlot[] unique) => fixture.Calculator(new RawSupportUnit(UnitId, 10, 5, 5, 1, 0, 0, null, [10], [10, 10], [10],
				[new(true, 1200, 0), new(true, 30, 0), new(true, 1200, 2), new(true, 30, 4)], unique, [], [], null, null)).CalculateSupport(UnitId).Unique;
			string Slots(IEnumerable<EquipSlot> slots) => string.Join(" ", slots.Select(slot => $"{(int)slot.Id}:{(bool)slot.IsSlot}:{(int)slot.EnhancementLevel}"));
			string Skills(UnitData unit) => string.Join(" ", unit.MainSkill.Select(skill => (int)skill.SkillId));
			var both = Support(new(true, 100, 1), new(true, 0, 1));
			Check(Slots(both.EquipSlot), "104001:True:5 103001:True:1 999999:False:0 199998:False:0", "Support equipment levels must come from the rows of the equipment's own promotion level.");
			Check(both.EquipSlot.Skip(2).All(slot => slot.EnhancementPt == 0 && slot.Rank == 0), true, "A sentinel or a missing equipment row must clear enhancement points and rank.");
			Check(ReferenceEquals(both.ExEquipSlot, both.CbExEquipSlot), true, "Trial support uses its guild EX list directly.");
			Check(both.ExSkill.Single().SkillId, 511, "A five-star support uses the evolved EX skill.");
			Check(Slots(both.UniqueEquipSlot), $"{EquipmentId}:True:30 {EquipmentId + 1}:True:0", "Support unique equipment must come from unit_unique_equipment for both slots.");
			Check(Skills(both), "12 13", "Each equipped unique slot must evolve its main skill.");
			var first = Support(new(true, 0, 1), new(false, 100, 1));
			Check(Slots(first.UniqueEquipSlot), $"{EquipmentId}:True:1 {EquipmentId + 1}:False:0", "An empty unique slot must keep its ID without a level.");
			Check(Skills(first), "12 3", "An empty unique slot must not evolve its main skill.");
		}
		static void NpcRecipe(Fixture fixture, int rank, int specialized, params int[] caps)
		{
			fixture.Table("labyrinth_npc_unit_data", "unit_id", "enhance_id");
			fixture.Row("labyrinth_npc_unit_data", ("unit_id", UnitId), ("enhance_id", 12));
			fixture.Table("labyrinth_npc_unit_enhance_data", "enhance_id", "connect_rank", "unique_equipment_1_is_ex");
			fixture.Row("labyrinth_npc_unit_enhance_data", ("enhance_id", 12), ("connect_rank", rank), ("unique_equipment_1_is_ex", specialized));
			fixture.Table("connect_rank_limit_common", "max_rank");
			foreach (int cap in caps) fixture.Row("connect_rank_limit_common", ("max_rank", cap));
		}
		foreach (var (rank, specialized, cap) in new[] { (1, 0, 3), (0, 1, 3), (0, 0, 6), (0, 0, 2) })
		{
			using var fixture = new Fixture();
			NpcRecipe(fixture, rank, specialized, cap, cap == 2 ? 3 : 9);
			using var growth = fixture.Calculator();
			bool rejected = false;
			try { growth.CalculateLabyrinthNpc(Raw(), null, 3); }
			catch (OpenPCR.OutOfBoundaryException) { rejected = true; }
			Check(rejected, true, "An NPC cap must match an inactive recipe and the first masterdata limit.");
		}
		using (var fixture = new Fixture())
		{
			NpcRecipe(fixture, 0, 0, 9, 6, 3);
			const int converted = 170301;
			fixture.Row("unit_conversion", ("unit_id", converted), ("original_unit_id", UnitId));
			fixture.Table("unit_data", "unit_id", "prefab_id");
			fixture.Row("unit_data", ("unit_id", converted), ("prefab_id", converted));
			fixture.Table("unit_skill_data", "unit_id", "union_burst_evolution", "main_skill_evolution_1", "main_skill_evolution_2", "main_skill_2", "ex_skill_evolution_1");
			fixture.Row("unit_skill_data", ("unit_id", converted), ("union_burst_evolution", 11), ("main_skill_evolution_1", 12), ("main_skill_evolution_2", 13), ("main_skill_2", 3), ("ex_skill_evolution_1", 511));
			using var growth = fixture.Calculator();
			var raw = Raw() with { UnitRarity = 6, UnionBurst = [new(1, 80, 7)], UnlockRarity6 = null };
			var first = growth.CalculateLabyrinthNpc(raw, null).Unique;
			var capped = growth.CalculateLabyrinthNpc(raw, null, 3);
			Check((capped.Unique.ConnectRank, capped.Unique.ConnectRankLimit, capped.Limited.ConnectRankLimit, first.ConnectRankLimit),
				(0, 3, 3, 0), "NPC cap metadata must survive preparation and stay local to its product.");
			var bonus = new Elements.Data.PartyEnhanceParameter([capped.Unique], new Elements.Data.ConnectRankTempData(), (int)eSystemId.LABYRINTH);
			Check((capped.Unique.GetConnectRankBonusLevel(), bonus.ConnectRankBuffParameterDictionary.Count, bonus.TranscendDamageParameterList.Count),
				(0, 0, 0), "An unranked NPC must not grant a party bonus.");
			bool rejected = false;
			try { _ = new Elements.Data.PartyEnhanceParameter([capped.Unique], new Elements.Data.ConnectRankTempData(), (int)eSystemId.CLAN_BATTLE); }
			catch (OpenPCR.OutOfBoundaryException) { rejected = true; }
			Check(rejected, true, "An NPC cap was accepted outside Labyrinth.");
			Check(growth.CalculateConvertedLabyrinthNpc(capped.Unique)?.Limited.ConnectRankLimit, 3, "Rarity conversion lost the NPC cap.");
			Check((first.UnionBurst[0].SkillId, first.UnionBurst[0].SkillLevel, first.UnionBurst[0].SlotNumber), (11, 80, 7), "Conversion preserves UB level and slot.");
			Check((first.MainSkill[0].SkillId, first.MainSkill[1].SkillId, first.MainSkill[1].SlotNumber), (12, 3, 1), "Conversion creates missing slots and evolves the first main skill.");
			Check((first.ExSkill[0].SkillId, first.ExSkill[0].SkillLevel), (511, 0), "Conversion creates a missing EX slot without granting levels.");
			var second = growth.CalculateLabyrinthNpc(raw with
			{
				UniqueEquipSlots = [new(0, false, 0), new(EquipmentId, true, 1)],
				MainSkill = [new(2, 15, 7), new(3, 20, 8)]
			}, null).Unique;
			Check((second.MainSkill[1].SkillId, second.MainSkill[1].SkillLevel, second.MainSkill[1].SlotNumber), (13, 20, 1), "An equipped second unique slot evolves the second main skill.");
		}
		using (var fixture = new Fixture())
		{
			fixture.Table("talent", "talent_id");
			fixture.Row("talent", ("talent_id", 2));
			foreach (var prefix in new[] { "talent", "team" })
			{
				fixture.Table(prefix + "_skill_node", ["node_id", "page_num", "pos_y", .. Enumerable.Range(1, 5).Select(i => "enhance_level_id_" + i)]);
				fixture.Row(prefix + "_skill_node", ("node_id", 1), ("page_num", 1), ("pos_y", 1), ("enhance_level_id_1", 1), ("enhance_level_id_3", 2), ("enhance_level_id_4", -2));
				fixture.Row(prefix + "_skill_node", ("node_id", 2), ("page_num", 2), ("pos_y", 2), ("enhance_level_id_2", 1));
				fixture.Table(prefix + "_skill_enhance_level", ["enhance_level_id", .. Enumerable.Range(1, 5).Select(i => "enhance_id_" + i)]);
				fixture.Table(prefix + "_skill_enhance_data", ["enhance_id", "parameter_type", "enhance_value", .. Enumerable.Range(1, 5).Select(i => "talent_id_" + i)]);
				foreach (int level in new[] { 1, 2 })
				{
					fixture.Row(prefix + "_skill_enhance_level", ("enhance_level_id", level), ("enhance_id_1", level));
					fixture.Row(prefix + "_skill_enhance_data", ("enhance_id", level), ("parameter_type", 1), ("enhance_value", level), ("talent_id_1", 2), ("talent_id_2", 2));
				}
			}
			fixture.Table("unit_role_mastery_id", "mastery_id", "unit_role_id", "slot_id");
			foreach (int id in new[] { 10103, 20103 }) fixture.Row("unit_role_mastery_id", ("mastery_id", id), ("unit_role_id", 1), ("slot_id", 3));
			fixture.Table("unit_role_mastery_enhance_data", "mastery_id", "slot_level", "enhance_level", "role_param_type_1", "enhance_value_1", "role_param_type_2", "enhance_value_2");
			fixture.Row("unit_role_mastery_enhance_data", ("mastery_id", 10103), ("slot_level", 1), ("enhance_level", 1), ("role_param_type_1", 7), ("enhance_value_1", 180));
			using var growth = fixture.Calculator(team: new(new([], [new(2, 1)], new(2, 1)), [new(1, [0, 0, 65537, 0], [-1, -1, 257, -1])]));
			var team = growth.CalculateTeam()!;
			// Completed talent page sums both target IDs (2+2). A team node and both current nodes apply each value once (2+1+1).
			Check(team.GetKnightEnhance(2)[eParamType.HP], 8, "Talent and team levels index positive IDs, with all prior nodes fully enhanced.");
			Check(team.GetRoleEnhance(1, new UnitCtrl())[eParamType.PHYSICAL_DAMAGE_UP_PERCENT], 180, "Use the first matching mastery with UInt16 slot and Byte enhancement keys.");
		}
		{
			// A zero base ID can still have an evolved skill. Unlock ranks belong to the original slots.
			var owner = new UnitParameter { UniqueData = new UnitData(), SkillData = new Elements.Data.MasterUnitSkillData.UnitSkillData() };
			owner.UniqueData.SetUnitRarity(5);
			owner.UniqueData.SetPromotionLevel((ePromotionLevel)9);
			var summon = new SkillLevelInfo();
			summon.SetSkillId(333);
			summon.SetSkillLevel(10);
			owner.UniqueData.SetUnionBurst([summon]);
			var curves = Enumerable.Repeat(new PreparedGrowthCurve(0, 0, 0, 0, 0), 17).ToArray();
			var definition = new SummonDefinition(101, 444, [new(0, 7, 201), new(202, 10, 212)],
				[], 0, null, null, new() { [(5, 9)] = curves });
			var products = new PreparedParameterProducts(new() { [101] = definition }, new() { [333] = [new(101, 0)] }, new());
			const SkillDefine.eSkillEvolutionType normal = SkillDefine.eSkillEvolutionType.NORMAL;
			const SkillDefine.eSkillEvolutionType evolution = SkillDefine.eSkillEvolutionType.EVOLUTION;
			var plain = products.CalculateSummon(owner, 101, 15, false, normal, normal).Unique.MainSkill.Single();
			Check((plain.SkillId, plain.SkillLevel), (202, 0), "Skipping slot one must not promote slot two.");
			var evolved = products.CalculateSummon(owner, 101, 15, false, evolution, normal).Unique.MainSkill;
			Check(evolved.Count, 2, "Select the evolved main skill before dropping empty slots.");
			Check((evolved[0].SkillId, evolved[0].SkillLevel), (201, 15), "Slot one uses the evolved ID and summon level.");
			Check((evolved[1].SkillId, evolved[1].SkillLevel), (202, 0), "Slot two keeps its own unlock rank.");
			var second = products.CalculateSummon(owner, 101, 15, false, normal, evolution).Unique.MainSkill.Single();
			Check((second.SkillId, second.SkillLevel), (212, 0), "Slot two evolves independently and retains its own unlock rank.");
			bool rejected = false;
			try { products.CalculateSummon(owner, 101, 15, false, normal, SkillDefine.eSkillEvolutionType.REVOLUTION); }
			catch (OpenPCR.OutOfBoundaryException) { rejected = true; }
			Check(rejected, true, "An unsupported summon skill form must be rejected.");
		}
		{
			const SkillDefine.eSkillEvolutionType evolution = SkillDefine.eSkillEvolutionType.EVOLUTION;
			var data = new UnitData();
			data.SetUnitRarity(5);
			data.SetBattleRarity(4);
			data.SetPromotionLevel((ePromotionLevel)7);
			data.SetUnionBurst([GrowthCalculator.Skill(101, 8)]);
			data.SetMainSkill([GrowthCalculator.Skill(102, 9)]);
			data.SetExSkill([GrowthCalculator.Skill(103, 10)]);
			data.SetFreeSkill([GrowthCalculator.Skill(105, 11)]);
			data.SetBonusParam(new RawStatusShort(13, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0).ToNative());
			var equip = new StatusParam();
			equip.SetHp(7);
			var part = new UnitParam();
			part.SetEquipParam(equip);
			data.SetUnitParam(part);
			var owner = new UnitParameter { UniqueData = data, SkillData = new Elements.Data.MasterUnitSkillData.UnitSkillData(sp_skill_1: 104) };
			PreparedGrowthCurve[] Curve(int offset) => Enumerable.Repeat(new PreparedGrowthCurve(0, 1, offset, 0, 0), 17).ToArray();
			var definition = new SummonDefinition(401, 301, [new(201, 8, 211), new(202, 9, 0)], [501, 502], 511, 7,
				new(311, 221, 222, 521), new() { [(3, 8)] = Curve(100), [(4, 7)] = Curve(200), [(5, 7)] = Curve(300), [(6, 7)] = Curve(400) });
			var products = new PreparedParameterProducts(new() { [401] = definition }, new()
			{
				[101] = [new(999, 0), new(401, 308), new(401, 0)],
				[102] = [new(401, 0)],
				[103] = [new(401, 0)],
				[104] = [new(401, 0)],
				[105] = [new(401, 0)]
			}, new());
			PreparedUnit Birth(bool equipment) => products.CalculateSummon(owner, 401, 20, equipment, evolution, evolution);
			var first = Birth(true);
			Check((first.Unique.UnitLevel, first.Unique.UnitRarity, first.Unique.BattleRarity, first.Unique.PromotionLevel), (20, 5, 4, ePromotionLevel.INVALID_VALUE),
				"Summon keeps the birth level, owner rarity pair and default promotion.");
			Check((first.Unique.UnitParam.BaseParam.Hp, first.UniqueInputs.Attribute(1)), (108L, 128L), "First matching UB action supplies growth level, rarity and rank before equipment and story inheritance.");
			Check((first.Unique.MainSkill[0].SkillId, first.Unique.MainSkill[0].SkillLevel, first.Unique.MainSkill[1].SkillId, first.Unique.MainSkill[1].SkillLevel), (211, 20, 202, 0),
				"Missing evolved IDs fall back to base IDs and the rank gate uses original slots.");
			Check((first.Unique.UnionBurst.Single().SkillLevel, first.Unique.ExSkill.Count, first.Unique.ExSkill[1].SkillId), (20, 2, 502), "EX choice uses current owner rarity and the summon birth level.");
			Check(ReferenceEquals(first.Unique.UnitParam.EquipParam, equip) && ReferenceEquals(first.Limited.BonusParam, data.BonusParam), true,
				"Both products inherit the actual owner's equipment and bonus references.");
			var again = Birth(false);
			Check((again.UniqueInputs.Attribute(1), again.Unique.ExSkill.Count), (108L, 0), "Without equipment a summon receives no inherited parameters or EX skills.");
			Check(!ReferenceEquals(first.Unique.MainSkill[0], first.Limited.MainSkill[0]) && !ReferenceEquals(first.Unique.MainSkill[0], again.Unique.MainSkill[0]), true,
				"Summon skill state must be independent across copies and births.");
			data.SetUnionBurst([]);
			Check(Birth(false).Unique.UnitParam.BaseParam.Hp, 209L, "A zero override uses the owner's current rarity and rank.");
			data.SetMainSkill([]);
			Check(Birth(false).Unique.UnitParam.BaseParam.Hp, 210L, "EX skills are searched before SP and free skills.");
			data.SetExSkill([]);
			Check(Birth(false).Unique.UnitParam.BaseParam.Hp, 200L, "The SP stub has no learned level.");
			owner.SkillData = new Elements.Data.MasterUnitSkillData.UnitSkillData();
			Check(Birth(false).Unique.UnitParam.BaseParam.Hp, 211L, "Free skills are searched last.");
			data.SetBattleRarity(0);
			Check(Birth(true).Unique.ExSkill.Single().SkillId, 511, "Five-star owners use the single evolved EX skill.");
			data.SetUnitRarity(6);
			var converted = Birth(false).Unique;
			Check((converted.UnionBurst[0].SkillId, converted.MainSkill[0].SkillId, converted.MainSkill[1].SkillId, converted.ExSkill[0].SkillId), (311, 221, 222, 521),
				"Six-star summon conversion runs before inherited equipment and uses no second unique slot.");
		}
		return assertions;
	}

	private static RawUnit Raw(params RawEquipSlot[] unique) => new(UnitId, 1, 5, 0, 1, 0, 0, 0, new(1, 1, 1, 0, 0, 0, 0),
		null, unique, null, null, [], [], [], [], null);

	/// <summary>In-memory tables holding only the inserted rows; every parameter column defaults to zero.</summary>
	private sealed class Fixture : IDisposable
	{
		private static readonly Dictionary<string, string[]> Tables = new()
		{
			["unit_conversion"] = ["unit_id", "original_unit_id"],
			["unit_promotion_status"] = ["unit_id", "promotion_level"],
			["unit_rarity"] = ["unit_id", "rarity"],
			["promotion_bonus"] = ["unit_id", "promotion_level"],
			["equipment_data"] = ["equipment_id", "promotion_level"],
			["equipment_enhance_rate"] = ["equipment_id"],
			["unique_equipment_data"] = ["equipment_id"],
			["unique_equip_enhance_rate"] = ["equipment_id", "min_lv", "max_lv"],
			["unique_equipment_enhance_rate"] = ["equipment_id"],
			["unlock_rarity_6"] = ["unit_id", "slot_id", "unlock_level"],
		};
		private readonly SqliteConnection connection = new("Data Source=:memory:");

		internal Fixture()
		{
			connection.Open();
			foreach (var (table, keys) in Tables)
			{
				string type = table == "unlock_rarity_6" ? "INTEGER" : "REAL";
				var parameters = table == "unit_rarity" ? GrowthCalculator.Columns.Concat(GrowthCalculator.GrowthColumns) : GrowthCalculator.Columns;
				Execute($"CREATE TABLE {table} ({string.Join(", ", keys.Select(key => key + " INTEGER NOT NULL").Concat(parameters.Select(column => $"{column} {type} NOT NULL DEFAULT 0")))})");
			}
		}
		internal void Row(string table, params (string Column, object Value)[] values) => Execute(
			$"INSERT INTO {table} ({string.Join(", ", values.Select(value => value.Column))}) VALUES ({string.Join(", ", values.Select(value => Convert.ToString(value.Value, CultureInfo.InvariantCulture)))})");
		/// <summary>An extra table of integer columns that default to zero.</summary>
		internal void Table(string table, params string[] columns) => Execute($"CREATE TABLE {table} ({string.Join(", ", columns.Select(column => column + " INTEGER NOT NULL DEFAULT 0"))})");
		internal GrowthCalculator Calculator(RawSupportUnit? support = null, RawTeamEnhance? team = null) => new(new GrowthInputs(Version, 1, [], new Dictionary<int, RawUnit>(), new Dictionary<int, RawExEquipment>(), team, null, support), connection, Version);
		private void Execute(string sql)
		{
			using var command = connection.CreateCommand();
			command.CommandText = sql;
			command.ExecuteNonQuery();
		}
		public void Dispose() => connection.Dispose();
	}
}
