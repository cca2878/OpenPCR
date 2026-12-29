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
			var definition = new SummonDefinition(101, 444, [new(0, 7), new(202, 10)], 0, 201,
				[], 0, null, null, new() { [(5, 9)] = curves });
			var products = new PreparedParameterProducts(false, new() { [101] = definition }, new() { [333] = [new(101, 0)] }, new());
			var plain = products.CalculateSummon(owner, 101, 15, equipment: false, evolved: false).Unique.MainSkill.Single();
			Check((plain.SkillId, plain.SkillLevel), (202, 0), "Skipping slot one must not promote slot two.");
			var evolved = products.CalculateSummon(owner, 101, 15, equipment: false, evolved: true).Unique.MainSkill;
			Check(evolved.Count, 2, "Select the evolved main skill before dropping empty slots.");
			Check((evolved[0].SkillId, evolved[0].SkillLevel), (201, 15), "Slot one uses the evolved ID and summon level.");
			Check((evolved[1].SkillId, evolved[1].SkillLevel), (202, 0), "Slot two keeps its own unlock rank.");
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
			["equipment_data"] = ["equipment_id"],
			["equipment_enhance_rate"] = ["equipment_id"],
			["unique_equipment_data"] = ["equipment_id"],
			["unique_equip_enhance_rate"] = ["equipment_id", "min_lv", "max_lv"],
			["unique_equipment_enhance_rate"] = ["equipment_id"],
			["unique_equipment_bonus"] = ["equipment_id", "min_lv"],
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
		internal GrowthCalculator Calculator() => new(new GrowthInputs(Version, 1, false, false, [], new Dictionary<int, RawUnit>(), new Dictionary<int, RawExEquipment>(), null, null), connection, Version);
		private void Execute(string sql)
		{
			using var command = connection.CreateCommand();
			command.CommandText = sql;
			command.ExecuteNonQuery();
		}
		public void Dispose() => connection.Dispose();
	}
}
