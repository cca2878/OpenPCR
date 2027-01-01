using System;
using System.Collections.Generic;
using System.Linq;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	/// <summary>Compile detached summon rules from masterdata for runtime parameter construction.</summary>
	/// <param name="stageEnemyIds">Stage enemies; extra-effect rows they key (target_value_1) get enemy products.</param>
	public PreparedParameterProducts PrepareParameters(IEnumerable<int> stageEnemyIds)
		=> PrepareParameters(stageEnemyIds, Array.Empty<PreparedUnit>());
	private PreparedParameterProducts PrepareParameters(IEnumerable<int> stageEnemyIds, IEnumerable<PreparedUnit> additionalEnemies, bool allowLabyrinth = false)
	{
		var catalog = master.GetOrAddSummonCatalog(allowLabyrinth, () => BuildSummonCatalog(allowLabyrinth));
		var enemies = new Dictionary<int, PreparedUnit>(catalog.SummonEnemies.Length);
		foreach (var (enemyId, isLabyrinth) in catalog.SummonEnemies)
			enemies.Add(enemyId, isLabyrinth ? CalculateLabyrinthEnemy(enemyId) : CalculateEnemy(enemyId));
		// Prepare extra_effect_data rows keyed by stage enemies; the processor selects by category and wave at setup.
		var stage = stageEnemyIds.ToHashSet();
		foreach (int stageId in stage)
			foreach (var row in master.GroupBy("extra_effect_data", "target_value_1", stageId))
				for (int index = 1; index <= 5; index++)
				{
					int id = row.Int("enemy_id_" + index);
					if (id != 0 && !enemies.ContainsKey(id) && master.Find("enemy_parameter", "enemy_id", id) is not null) enemies.Add(id, CalculateEnemy(id));
				}
		// Summon, extra-effect and difficulty rows share templates; Enemy(id) returns a fresh product for each birth.
		foreach (var enemy in additionalEnemies) enemies.TryAdd(enemy.Unique.Id, enemy);
		return new(catalog.Definitions, catalog.Relations, enemies);
	}
	[global::OpenPCR.Migration("8176965c-b92d-476e-8ed7-7aecbb5aa53e")]
	[global::OpenPCR.Migration("94cd63fb-f409-4eef-a163-561eda7a3a8e")]
	[global::OpenPCR.Migration("50420e0a-44de-4781-b397-ca13ef481a09")]
	private GrowthMasterData.CachedSummonCatalog BuildSummonCatalog(bool allowLabyrinth)
	{
		var relations = new Dictionary<int, SummonActionSpec[]>();
		foreach (var skill in master.Rows("skill_data"))
		{
			List<SummonActionSpec>? values = null;
			for (int index = 1; index <= SkillInputValidation.SlotCount; index++)
			{
				int actionId = skill.Int("action_" + index);
				if (actionId == 0) continue;
				var action = master.Find("skill_action", "action_id", actionId);
				if (action is not null && action.Int("action_type") == 15)
				{
					values ??= new List<SummonActionSpec>();
					// Summon actions scale Value2 only. Value4 is narrowed to Single before truncation.
					values.Add(new(action.Int("action_detail_2"), NativeNumeric.ToInt32((float)action.Double("action_value_4"))));
				}
			}
			if (values is not null) relations.Add(skill.Int("skill_id"), values.ToArray());
		}
		var definitions = new Dictionary<int, SummonDefinition>();
		var summonEnemies = new List<(int EnemyId, bool IsLabyrinth)>();
		foreach (int id in relations.Values.SelectMany(values => values).Select(value => value.UnitId).Distinct())
		{
			if (id >= 1000000)
			{
				if (master.Find("enemy_parameter", "enemy_id", id) is not null) summonEnemies.Add((id, false));
				else if (allowLabyrinth && master.Find("labyrinth_enemy_parameter", "enemy_id", id) is not null) summonEnemies.Add((id, true));
				continue;
			}
			if (id == 0 || master.Find("unit_data", "unit_id", id) is null) continue;
			int original = Original(id); var skills = master.Require("unit_skill_data", "unit_id", id);
			var curves = new Dictionary<(int Rarity, int Rank), PreparedGrowthCurve[]>();
			var ranks = master.GroupBy("unit_promotion_status", "unit_id", original).Select(row => row.Int("promotion_level")).Append(1).Distinct();
			foreach (int rank in ranks)
				for (int rarity = 1; rarity <= 6; rarity++)
				{
					var rarityRow = master.Find("unit_rarity", "unit_id", original, "rarity", rarity);
					var promotion = rank > 1 ? master.Require("unit_promotion_status", "unit_id", original, "promotion_level", rank) : null;
					var bonus = master.Find("promotion_bonus", "unit_id", original, "promotion_level", rank);
					var statCurves = new PreparedGrowthCurve[17];
					for (int type = 1; type <= 17; type++)
					{
						double growth = rarityRow?.Double(GrowthColumns[type - 1]) ?? 0;
						statCurves[type - 1] = new PreparedGrowthCurve(promotion?.Float(Columns[type - 1]) ?? 0, growth, Float(rarityRow, type), type <= 6 ? growth * rank : 0, DecimalDouble((float)Float(bonus, type)));
					}
					curves.Add((rarity, rank), statCurves);
				}
			var main = Enumerable.Range(1, 10).Select(index => new SummonSkillSpec(skills.Int("main_skill_" + index),
				master.Find("unlock_skill_data", "unlock_skill", 200 + index)?.Int("promotion_level"),
				index <= 2 ? skills.Int("main_skill_evolution_" + index) : 0)).ToArray();
			var conversion = master.Find("unit_conversion", "original_unit_id", id);
			SummonConversion? converted = null;
			if (conversion is not null)
			{
				var convertedSkills = master.Require("unit_skill_data", "unit_id", conversion.Int("unit_id"));
				converted = new(convertedSkills.Int("union_burst_evolution"), convertedSkills.Int("main_skill_evolution_1"), convertedSkills.Int("main_skill_2"), convertedSkills.Int("ex_skill_evolution_1"));
			}
			definitions.Add(id, new(master.Require("unit_data", "unit_id", id).Int("prefab_id"), skills.Int("union_burst"), main,
				Enumerable.Range(1, 5).Select(index => skills.Int("ex_skill_" + index)).ToArray(), skills.Int("ex_skill_evolution_1"),
				master.Find("unlock_skill_data", "unlock_skill", 301)?.Int("promotion_level"), converted, curves));
		}
		return new(relations, definitions, summonEnemies.ToArray());
	}
	public PreparedAccountGrowth PrepareAccountGrowth()
	{
		var inventory = ActiveInput.ExEquipment.Values.Select(entry => new PreparedExtraEquipmentIdentity(entry.SerialId, entry.ExEquipmentId)).ToArray();
		return new(inventory);
	}
}
