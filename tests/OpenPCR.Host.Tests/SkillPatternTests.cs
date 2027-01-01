using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle.Core;
using Elements.Data;
using Microsoft.Data.Sqlite;
using OpenPCR;
using OpenPCR.Growth;
using OpenPCR.Host;

internal static class SkillPatternTests
{
	internal static void Run(Action<bool, string> check)
	{
		CheckPreparation(check);
		var old = ManagerSingleton<MasterDataManager>.Instance;
		var manager = (MasterDataManager)RuntimeHelpers.GetUninitializedObject(typeof(MasterDataManager));
		var rows = new Dictionary<int, MasterUnitAttackPattern.UnitAttackPattern>
		{
			[101] = new(101, 1, 5, 10, 1001, 0, 2001, 1003, 2002, 1002, 1003, 0, 1, 1001),
			[102] = new(102, 1, 1, 3, 1001, 2001, 1),
			[103] = new(103, 1, 2, 2, 1001, 2001),
			[104] = new(104, 1, 2, 2, 2001, 1001),
			[105] = new(105, 1, 1, 1, 2001),
			[106] = new(106, 1, 14, 14, atk_pattern_14: 1002, atk_pattern_15: 1001)
		};
		var patterns = new MasterUnitAttackPattern(null);
		RuntimeBinding.Set(patterns, "_lazyPrimaryKeyDictionary", rows);
		RuntimeBinding.Set(manager, "masterUnitAttackPattern", patterns);
		RuntimeBinding.Instance(typeof(ManagerSingleton<>), typeof(MasterDataManager), manager);
		try
		{
			CheckSkillValues(manager, check);
			var unit = new UnitCtrl();
			var abnormal = new UnitComponentAbnormal(unit, null, null);
			RuntimeBinding.Set(unit, "ComponentAbnormal", abnormal);
			var data = new MasterUnitSkillData.UnitSkillData(main_skill_1: 11, main_skill_2: 12, main_skill_3: 13,
				main_skill_evolution_1: 21, main_skill_evolution_2: 22, main_skill_revolution_1: 31, main_skill_revolution_2: 32,
				sp_skill_1: 41, sp_skill_2: 42, sp_skill_evolution_1: 51, sp_skill_evolution_2: 52, sp_skill_revolution_1: 61, sp_skill_revolution_2: 62);
			var levels = new Dictionary<int, int> { [11] = 0, [12] = 10, [13] = 0, [21] = 10, [22] = 20, [31] = 0, [32] = 0, [61] = 10, [62] = 20 };
			var pattern = new UnitComponentActionPattern(unit, 1, levels);
			pattern.RegisterComponentSet(unit);
			pattern.Setup(data);
			pattern.Reset();
			check(pattern.ActionPatternDictionary[101].SequenceEqual([21, 51, 1]), "Opening skips zero codes and substitutes a basic attack for an unlearned main skill.");
			check(pattern.ActionPatternLoopDictionary[101].SequenceEqual([52, 22, 1]), "Loop must stop at its first zero and use the main skill level to select SP.");
			check(!abnormal.AttackWhenSilence, "A fallback basic attack must not set AttackWhenSilence.");
			check(unit.MainSkill1EvolutionType == SkillDefine.eSkillEvolutionType.NORMAL && unit.MainSkill2EvolutionType == SkillDefine.eSkillEvolutionType.EVOLUTION,
				"Only loop main skills update inherited forms.");
			check(pattern.GetFirstActionSkillId() == 21 && pattern.MoveToNext() == 51 && pattern.MoveToNext() == 1 && pattern.MoveToNext() == 52 && pattern.ActionPatternIsLoop,
				"Opening must lead to the first loop action.");
			pattern.CreateAttackPattern(data, 102);
			check(unit.MainSkill1EvolutionType == SkillDefine.eSkillEvolutionType.EVOLUTION && abnormal.AttackWhenSilence, "Explicit attacks and evolved loop skills must publish their flags.");
			pattern.CreateAttackPattern(data, 106);
			check(pattern.ActionPatternLoopDictionary[106].Single() == 21, "Pattern index 14 reads column 15.");
			levels[21] = 0;
			pattern.CreateAttackPattern(data, 102);
			check(pattern.ActionPatternLoopDictionary[102].SequenceEqual([21, 51, 1]), "Cached patterns must not be recomputed.");
			pattern.CreateAttackPattern(data, 103);
			check(pattern.ActionPatternDictionary[103].Single() == 1 && pattern.ActionPatternLoopDictionary[103].Single() == 41, "A dormant third form cannot activate an unlearned main or SP skill.");

			Skill Build(int id) => new() { SkillId = id, Level = 5, ActionParameters = [] };
			var actions = new UnitActionController
			{
				SpecialSkillList = [Build(41), Build(42)],
				SpecialSkillEvolutionList = [Build(51), Build(52)],
				SpecialSkillRevolutionList = [Build(61), Build(62)]
			};
			RuntimeBinding.Set(unit, "UnitActionController", actions);
			unit.LevelFixedSpSkillIdList.AddRange([42, 52, 62]);
			pattern.ChangeAttackPattern(102, 17);
			check(pattern.CurrentActionPatternId == 102 && pattern.ActionPatternIndex == 0 && pattern.ActionPatternIsLoop, "Switching to a loop-only pattern must reset its cursor.");
			foreach (var group in new[] { actions.SpecialSkillList, actions.SpecialSkillEvolutionList, actions.SpecialSkillRevolutionList })
				check(group[0].Level == 17 && group[1].Level == 5, "Every SP list must update its non-fixed levels.");

			levels[31] = 1;
			foreach (int id in new[] { 104, 105, 102, 103 })
			{
				var fresh = new UnitComponentActionPattern(unit, 1, levels);
				fresh.RegisterComponentSet(unit);
				try { fresh.CreateAttackPattern(data, id); check(false, "Accepted a selected third skill form."); }
				catch (OutOfBoundaryException error) { check(error.Member.Contains("REVOLUTION", StringComparison.Ordinal), error.Message); }
			}
		}
		finally { RuntimeBinding.Instance(typeof(ManagerSingleton<>), typeof(MasterDataManager), old); }
	}

	private static void CheckSkillValues(MasterDataManager manager, Action<bool, string> check)
	{
		var actions = new MasterSkillAction(null);
		var replacements = new MasterLabyrinthSkillActionReplace(null);
		var skills = new MasterSkillData(null);
		RuntimeBinding.Set(manager, "masterSkillAction", actions);
		RuntimeBinding.Set(manager, "masterLabyrinthSkillActionReplace", replacements);
		RuntimeBinding.Set(manager, "masterSkillData", skills);
		RuntimeBinding.Set(actions, "_lazyPrimaryKeyDictionary", new Dictionary<int, MasterSkillAction.SkillAction>
		{
			[11] = new(11, action_type: 15, action_value_2: 5, action_value_3: 2, action_value_4: 100.999999),
			[12] = new(12, action_type: 132, action_value_1: 4, action_value_2: 2, action_value_4: 7, action_value_5: 3),
			[13] = new(13, action_type: 27, action_value_2: 10, action_value_3: 5, action_value_4: 0),
			[14] = new(14, action_type: 74, action_value_2: 10, action_value_3: 5, action_value_4: Math.BitDecrement(1d))
		});
		var row = new MasterSkillData.SkillData(skill_id: 9, action_1: 11, action_2: 12, action_3: 13, action_4: 14);
		RuntimeBinding.Set(skills, "_lazyPrimaryKeyDictionary", new Dictionary<int, MasterSkillData.SkillData> { [9] = row });
		var values = Elements.Utility.SkillUtility.GetSkillData(9, 8).ActionInfoList.Select(action => action.ActionValue).ToArray();
		check(values.Length == 4 && values[0].Value2 == 21f && values[0].Value4 == 101f, "Summon Value4 narrows to Single without level scaling.");
		check(values[1].Value1 == 20f && values[1].Value4 == 31f, "Action 132 scales Value1 and Value4 independently.");
		check(values[2].Value2 == 58f && values[3].Value2 == 10f, "Actions 27 and 74 compare the original Double before selecting growth.");

		var overrides = new MasterUnitSkillDataRf(null);
		var earlier = new MasterUnitSkillDataRf.UnitSkillDataRf(1, 90, 91, 10);
		var later = new MasterUnitSkillDataRf.UnitSkillDataRf(2, 90, 92, 20);
		RuntimeBinding.Set(manager, "masterUnitSkillDataRf", overrides);
		RuntimeBinding.Set(overrides, "_dictionaryOfListWithSkillId", new Dictionary<int, List<MasterUnitSkillDataRf.UnitSkillDataRf>> { [90] = [later, earlier] });
		RuntimeBinding.Set(overrides, "_dictionaryOfListWithRfSkillId", new Dictionary<int, List<MasterUnitSkillDataRf.UnitSkillDataRf>> { [92] = [later] });
		check(UnitUtility.GetSkillIdConsiderOverride(92, 9) == 90 && UnitUtility.GetSkillIdConsiderOverride(92, 10) == 91 &&
			UnitUtility.GetSkillIdConsiderOverride(92, 20) == 92, "Reverse skill substitution before applying ordered minimum levels.");

		var reduction = new MasterEReduction(null);
		var low = new MasterEReduction.EReduction(1, 1);
		var high = new MasterEReduction.EReduction(2, 101, 10, 0.1, 8, 0.05, 6, 0.025, 4, 0.01, 2, 0.005);
		RuntimeBinding.Set(manager, "masterEReduction", reduction);
		RuntimeBinding.Set(reduction, "_strictPrimaryKeyDictionary", new Dictionary<int, MasterEReduction.EReduction> { [1] = low, [2] = high });
		check(UnitUtility.CalcDamageTpReduceRate(0, 0) == 1d && high.DamageTpReduceRateArray is null, "Team level zero bypasses damage TP reduction.");
		check(UnitUtility.CalcDamageTpReduceRate(100, 1) == 1d && UnitUtility.CalcDamageTpReduceRate(101, 1) == 1d - 2 * 0.1 - 2 * 0.05 - 2 * 0.025 - 2 * 0.01 - 2 * 0.005,
			"Select the highest eligible border and subtract all five threshold bands in order.");
		var cache = high.DamageTpReduceRateArray;
		check(cache != null && cache.Length == (int)ePromotionLevel.LEVEL_50 && UnitUtility.CalcDamageTpReduceRate(110, 11) == 1d && ReferenceEquals(high.DamageTpReduceRateArray, cache),
			"Damage TP reduction caches every promotion on its selected row.");
	}

	private static void CheckPreparation(Action<bool, string> check)
	{
		using var db = new SqliteConnection("Data Source=:memory:");
		db.Open();
		using var command = db.CreateCommand();
		command.CommandText = $"""
			CREATE TABLE skill_data(skill_id, skill_cast_time REAL DEFAULT 0,
				{string.Join(", ", Enumerable.Range(1, 20).Select(i => $"action_{i} DEFAULT 0, depend_action_{i} DEFAULT 0"))});
			INSERT INTO skill_data(skill_id, action_1, action_11) VALUES (21, 20, 0), (31, 0, 0), (41, 0, 900);
			CREATE TABLE skill_action(action_id, action_type, action_detail_1, action_detail_2, action_value_3, action_value_4);
			INSERT INTO skill_action VALUES(20, 15, 0, 2, 0.0, 100.999999);
			CREATE TABLE unit_skill_data(unit_id, union_burst DEFAULT 0, sp_union_burst DEFAULT 0, ex_skill_evolution_1 DEFAULT 0,
				{string.Join(", ", Enumerable.Range(1, 10).Select(i => $"main_skill_{i} DEFAULT 0"))},
				{string.Join(", ", Enumerable.Range(1, 5).Select(i => $"ex_skill_{i} DEFAULT 0, sp_skill_{i} DEFAULT 0"))},
				{string.Join(", ", Enumerable.Range(1, 2).Select(i => $"main_skill_evolution_{i} DEFAULT 0, main_skill_revolution_{i} DEFAULT 0, sp_skill_evolution_{i} DEFAULT 0, sp_skill_revolution_{i} DEFAULT 0"))});
			INSERT INTO unit_skill_data(unit_id, main_skill_1, main_skill_evolution_1) VALUES (1, 11, 21), (2, 31, 41);
			CREATE TABLE unit_attack_pattern(pattern_id, loop_start, loop_end, atk_pattern_14, atk_pattern_15);
			INSERT INTO unit_attack_pattern VALUES(101, 14, 14, 1001, 0);
			CREATE TABLE unit_skill_data_rf(skill_id, rf_skill_id);
			CREATE TABLE unit_data(unit_id, prefab_id);
			INSERT INTO unit_data VALUES(2, 2);
			CREATE TABLE unlock_skill_data(unlock_skill, promotion_level);
			INSERT INTO unlock_skill_data VALUES(201, 1);
			CREATE TABLE unit_promotion_status(unit_id, promotion_level);
			CREATE TABLE unit_rarity(unit_id, rarity);
			CREATE TABLE promotion_bonus(unit_id, promotion_level);
			CREATE TABLE unit_conversion(original_unit_id, unit_id);
			""";
		command.ExecuteNonQuery();
		const string version = "200001010000";
		using var growth = new GrowthCalculator(new(version, 1, [], new Dictionary<int, RawUnit>(), new Dictionary<int, RawExEquipment>(), null, null), db, version);
		var products = growth.PrepareParameters([]);
		var owner = new UnitData();
		owner.SetId(1);
		owner.SetUnitRarity(5);
		var skill = new SkillLevelInfo();
		skill.SetSkillId(21);
		skill.SetSkillLevel(10);
		owner.SetMainSkill([skill]);
		new SkillInputChecks(db).RequireUnitSkills(owner, 1, false, products);
		command.CommandText = "UPDATE unit_attack_pattern SET atk_pattern_14=0, atk_pattern_15=1001";
		command.ExecuteNonQuery();
		try
		{
			new SkillInputChecks(db).RequireUnitSkills(owner, 1, false, products);
			check(false, "Skipped the evolved summon selected by attack column 15.");
		}
		catch (OutOfBoundaryException error)
		{
			check(error.Member.Contains("action_11=900", StringComparison.Ordinal), error.Message);
		}
	}
}
