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
			fixture.Table("labyrinth_difficulty_enemy_data", ["difficulty", .. Enumerable.Range(1, 5).Select(i => "enemy_id_" + i)]);
			fixture.Row("labyrinth_difficulty_enemy_data", ("difficulty", 1));
			fixture.Table("labyrinth_relic", "relic_id", "relic_mark_id", "relic_mark_count", "effect_group_id");
			fixture.Row("labyrinth_relic", ("relic_id", 1), ("effect_group_id", 1));
			fixture.Table("labyrinth_relic_effect_group", ["effect_group_id", .. Enumerable.Range(1, 5).Select(i => "effect_id_" + i)]);
			fixture.Row("labyrinth_relic_effect_group", ("effect_group_id", 1), ("effect_id_1", 1), ("effect_id_2", 2), ("effect_id_3", 3));
			fixture.Table("labyrinth_relic_effect", "effect_id", "effect_type", "effect_value_1", "effect_value_2", "effect_value_3", "effect_value_4");
			foreach (int id in new[] { 1, 2 })
				fixture.Row("labyrinth_relic_effect", ("effect_id", id), ("effect_type", 14), ("effect_value_1", 2), ("effect_value_2", 1500000000));
			fixture.Row("labyrinth_relic_effect", ("effect_id", 3), ("effect_type", 14), ("effect_value_1", 4), ("effect_value_2", 1500000000), ("effect_value_3", 30), ("effect_value_4", 2));
			fixture.Table("labyrinth_relic_mark_effect", "relic_mark_id");
			fixture.Table("skill_action", "action_type");
			fixture.Table("labyrinth_enhance_node", "node_id", "effect_id");
			fixture.Table("labyrinth_enhance_data", "effect_id", "effect_type", "effect_value_1");
			fixture.Row("labyrinth_enhance_data", ("effect_id", 1), ("effect_type", 2), ("effect_value_1", 1500000000));
			foreach (int id in new[] { 1, 2 }) fixture.Row("labyrinth_enhance_node", ("node_id", id), ("effect_id", 1));
			using var growth = fixture.Calculator();
			var mode = growth.PrepareLabyrinthMode(new(1, 3, [], [new(1, 0, 0)], [1, 2]));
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
			fixture.Row("unique_equipment_data", ("equipment_id", EquipmentId), ("dodge", 100d));
			fixture.Row("unique_equip_enhance_rate", ("equipment_id", EquipmentId), ("min_lv", 2), ("max_lv", 10), ("dodge", 7d));
			fixture.Row("unique_equip_enhance_rate", ("equipment_id", EquipmentId), ("min_lv", 11), ("max_lv", -1), ("dodge", 9d));
			fixture.Row("unique_equipment_enhance_rate", ("equipment_id", EquipmentId), ("dodge", 20d));
			var growth = fixture.Calculator();
			int Equipment(int level) => growth.CalcEquipParameter(Dodge, Raw(new RawEquipSlot(EquipmentId, true, level)).ToNative());
			Check(Equipment(0), 80, "A level below the first segment must use unique_equipment_enhance_rate with level offset -1.");
			Check(Equipment(1), 100, "The first segment starts one level before its min_lv.");
			Check(Equipment(3), 114, "A matched segment must not use the fallback table.");
			Check(Equipment(11), 172, "Later segments must include the completed earlier segments.");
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
			fixture.Row("unit_promotion", ("unit_id", UnitId), ("promotion_level", 1), ("equip_slot_1", 104001), ("equip_slot_2", 103001), ("equip_slot_3", 999999));
			fixture.Row("unit_promotion_status", ("unit_id", UnitId), ("promotion_level", 1)); fixture.Row("unit_rarity", ("unit_id", UnitId), ("rarity", 5));
			fixture.Row("equipment_data", ("equipment_id", 104001), ("promotion_level", 4)); fixture.Row("equipment_data", ("equipment_id", 103001), ("promotion_level", 3));
			fixture.Table("equipment_enhance_data", "promotion_level", "equipment_enhance_level", "total_point");
			foreach (var (promotion, level, point) in new[] { (2, 1, 20), (3, 1, 30), (3, 3, 160), (4, 3, 300), (4, 5, 1200) })
				fixture.Row("equipment_enhance_data", ("promotion_level", promotion), ("equipment_enhance_level", level), ("total_point", point));
			fixture.Table("unit_unique_equipment", "unit_id", "equip_slot", "equip_id");
			fixture.Row("unit_unique_equipment", ("unit_id", UnitId), ("equip_slot", 1), ("equip_id", EquipmentId)); fixture.Row("unit_unique_equipment", ("unit_id", UnitId), ("equip_slot", 2), ("equip_id", EquipmentId + 1));
			fixture.Table("unique_equipment_enhance_data", "equip_slot", "enhance_level", "total_point"); fixture.Row("unique_equipment_enhance_data", ("equip_slot", 1), ("enhance_level", 30), ("total_point", 100));
			UnitData Support(params RawSupportEquipSlot[] unique) => fixture.Calculator(new RawSupportUnit(UnitId, 10, 5, 5, 1, 0, 0, null, [10], [10, 10], [10],
				[new(true, 1200, 0), new(true, 30, 0), new(false, 0, 0)], unique, [], [], null, null)).CalculateSupport(UnitId).Unique;
			string Slots(IEnumerable<EquipSlot> slots) => string.Join(" ", slots.Select(slot => $"{(int)slot.Id}:{(bool)slot.IsSlot}:{(int)slot.EnhancementLevel}"));
			string Skills(UnitData unit) => string.Join(" ", unit.MainSkill.Select(skill => (int)skill.SkillId));
			var both = Support(new(true, 100, 1), new(true, 0, 1));
			Check(Slots(both.EquipSlot), "104001:True:5 103001:True:1 999999:False:0", "Support equipment levels must come from the rows of the equipment's own promotion level.");
			Check(Slots(both.UniqueEquipSlot), $"{EquipmentId}:True:30 {EquipmentId + 1}:True:0", "Support unique equipment must come from unit_unique_equipment for both slots.");
			Check(Skills(both), "12 13", "Each equipped unique slot must evolve its main skill.");
			var first = Support(new(true, 0, 1), new(false, 100, 1));
			Check(Slots(first.UniqueEquipSlot), $"{EquipmentId}:True:1 {EquipmentId + 1}:False:0", "An empty unique slot must keep its ID without a level.");
			Check(Skills(first), "12 3", "An empty unique slot must not evolve its main skill.");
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
		internal GrowthCalculator Calculator(RawSupportUnit? support = null) => new(new GrowthInputs(Version, 1, [], new Dictionary<int, RawUnit>(), new Dictionary<int, RawExEquipment>(), null, null, support), connection, Version);
		private void Execute(string sql)
		{
			using var command = connection.CreateCommand();
			command.CommandText = sql;
			command.ExecuteNonQuery();
		}
		public void Dispose() => connection.Dispose();
	}
}
