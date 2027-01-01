using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using Microsoft.Data.Sqlite;
using OpenPCR.Growth;
using SkillSlot = Pcr.Prefab.SkillSlot;
using SlotName = Pcr.Prefab.SlotName;
using UnitPrefab = Pcr.Prefab.UnitPrefab;
using Evolution = Elements.SkillDefine.eSkillEvolutionType;

namespace OpenPCR.Host;

/// <summary>Check the skills enabled by this battle's products while the preparation database is open.</summary>
internal sealed class SkillInputChecks(SqliteConnection database, PrefabInputs? prefabs = null)
{
	private readonly GrowthMasterData rows = new(database);

	private static void CheckAction(GrowthMasterData.Row row)
		=> SkillInputValidation.RequireAction(row.Int("action_id"), checked((ushort)row.Int("action_type")),
			row.Int("action_detail_1"), row.Double("action_value_3"));

	// SkillData.SetUp skips absent actions. Only an allied Labyrinth action can be replaced.
	internal void RequireSkill(int skillId, bool replace, Action<GrowthMasterData.Row>? onSummon = null)
	{
		var row = rows.Require("skill_data", "skill_id", skillId);
		var skill = MasterInputs.ReadSkill(skillId, row.Double("skill_cast_time"), row.Int);
		foreach (int actionId in skill.ActionIds)
		{
			if (actionId == 0 || rows.Find("skill_action", "action_id", actionId) is not { } action) continue;
			if (replace) action = rows.Find("labyrinth_skill_action_replace", "action_id", actionId) ?? action;
			CheckAction(action);
			if (action.Int("action_type") == (int)Elements.Battle.Core.eActionType.SUMMON) onSummon?.Invoke(action);
		}
	}

	internal void RequireEquipmentSkills(UnitData owner, PreparedAccountGrowth account, bool replace)
	{
		if (owner.ExEquipSlot is null) return;
		foreach (var slot in owner.ExEquipSlot)
		{
			int id = slot.ExEquipmentId;
			if (slot.SerialId != 0)
				id = account.ExtraEquipment.FirstOrDefault(item => item.SerialId == slot.SerialId)?.EquipmentId ?? id;
			if (id == 0) continue;
			var equipment = rows.Require("ex_equipment_data", "ex_equipment_id", id);
			for (int i = 1; i <= 2; i++)
			{
				int skill = equipment.Int("passive_skill_id_" + i);
				if (skill != 0) RequireSkill(skill, replace);
			}
		}
	}

	// Templates also include unrelated summons. Only follow actions enabled by an actor in this scene.
	private readonly HashSet<(int Id, bool Ally)> checkedEnemies = new();
	private readonly HashSet<(int Id, int Level, int Rank, int Rarity, int BattleRarity, bool Equipment, bool Ally, Evolution First, Evolution Second)> checkedSummons = new();

	internal void RequireBattleSkills(PreparedBattleProducts products, int category, int questId = 0, PreparedLabyrinthInputs? mode = null)
	{
		if (products.Arena is { } arena)
		{
			foreach (var unit in arena.Attackers.Concat(arena.Defenders))
			{
				RequireUnitSkills(unit.Unique, unit.BattleUnitId, false, products.Parameters, unit.PrefabId);
				RequireEquipmentSkills(unit.Unique, products.Account, false);
			}
			return;
		}
		bool labyrinth = mode != null;
		var players = products.Support is null ? products.Owned : products.Owned.Append(products.Support);
		foreach (var unit in players)
		{
			// UnitUiCtrl passes owned clan and trial units through AlterUnitDataLevelLimit before
			// UnitCtrl builds its skill levels. Support and Labyrinth retain their original levels.
			var owner = labyrinth || ReferenceEquals(unit, products.Support) ? unit.Unique : unit.Limited;
			int id = owner.Id;
			if (owner.UnitRarity >= 6) id = rows.Find("unit_conversion", "original_unit_id", id)?.Int("unit_id") ?? id;
			RequireUnitSkills(owner, id, labyrinth, products.Parameters, unit.PrefabId);
			RequireEquipmentSkills(labyrinth ? unit.Unique : unit.Limited, products.Account, labyrinth);
		}
		foreach (var enemy in products.Enemies)
		{
			var row = rows.Require(labyrinth ? "labyrinth_enemy_parameter" : "enemy_parameter", "enemy_id", enemy.Unique.Id);
			RequireUnitSkills(enemy.Unique, row.Int("unit_id"), false, products.Parameters, enemy.PrefabId);
		}
		if (mode != null)
		{
			RequireEnemy(products.Parameters, 770999901, false);
			foreach (int id in mode.DifficultyEnemies) RequireEnemy(products.Parameters, id, false);
		}

		// Both clan processors use the first wave enemy and the clan category. Labyrinth uses the quest ID.
		int target = labyrinth ? questId : products.Enemies[0].Unique.Id;
		int content = labyrinth ? category : (int)eBattleCategory.CLAN_BATTLE;
		var extra = rows.GroupBy("extra_effect_data", "target_value_1", target)
			.FirstOrDefault(row => row.Int("content_type") == content && row.Int("target_value_2") == 0);
		if (extra == null) return;
		for (int slot = 1; slot <= 5; slot++)
		{
			int id = extra.Int("enemy_id_" + slot);
			if (id != 0) RequireEnemy(products.Parameters, id, false);
		}
	}

	private void RequireEnemy(PreparedParameterProducts products, int id, bool replace)
	{
		if (!checkedEnemies.Add((id, replace))) return;
		var row = rows.Find("enemy_parameter", "enemy_id", id) ?? rows.Require("labyrinth_enemy_parameter", "enemy_id", id);
		var enemy = products.Enemy(id);
		RequireUnitSkills(enemy.Unique, row.Int("unit_id"), replace, products, enemy.PrefabId);
	}

	// setSkillParameter initializes the authored override children before min_lv selects the active skill.
	private void RequireOverrides(int id, SkillSlot slot, bool replace)
	{
		var list = rows.GroupBy("unit_skill_data_rf", "skill_id", id);
		for (int i = 0; i < list.Length && i < slot.OverrideSkills.Count; i++)
		{
			int child = list[i].Int("rf_skill_id");
			RequireSkill(child, replace);
			RequireOverrides(child, slot.OverrideSkills[i], replace);
		}
	}

	private static int SlotId(GrowthMasterData.Row skills, SkillSlot slot) => slot.SlotName switch
	{
		SlotName.UnionBurstList => skills.Int("union_burst"),
		SlotName.UnionBurstEvolutionList => skills.Int("union_burst_evolution"),
		SlotName.MainSkillList when slot.Ordinal is >= 0 and < 10 => skills.Int("main_skill_" + (slot.Ordinal + 1)),
		SlotName.MainSkillEvolutionList when slot.Ordinal is >= 0 and < 2 => skills.Int("main_skill_evolution_" + (slot.Ordinal + 1)),
		SlotName.SpecialSkillList when slot.Ordinal is >= 0 and < 5 => skills.Int("sp_skill_" + (slot.Ordinal + 1)),
		SlotName.SpecialSkillEvolutionList when slot.Ordinal is >= 0 and < 2 => skills.Int("sp_skill_evolution_" + (slot.Ordinal + 1)),
		SlotName.SubUnionBurstList => skills.Int("sp_union_burst"),
		_ => 0
	};

	// The resource closure includes unreleased variants and disabled enemy skills. Check only the
	// positive levels of this battle's products, together with the special and override skills they enable.
	internal void RequireUnitSkills(UnitData unit, int resourceId, bool replace, PreparedParameterProducts? parameters = null, int prefabId = 0)
	{
		var skills = rows.Require("unit_skill_data", "unit_id", resourceId);
		var levels = new Dictionary<int, int>();
		UnitPrefab? prefab = null;
		List<(GrowthMasterData.Row Action, int Level)>? summons = null;
		void CheckForm(int id)
		{
			if (id == skills.Int("main_skill_revolution_1") || id == skills.Int("main_skill_revolution_2") ||
				id == skills.Int("sp_skill_revolution_1") || id == skills.Int("sp_skill_revolution_2"))
				throw new OutOfBoundaryException($"unit_skill_data unit_id={resourceId}, REVOLUTION skill_id={id}");
		}
		void Select(int id, int level)
		{
			if (id == 0 || level <= 0) return;
			CheckForm(id);
			var original = rows.GroupBy("unit_skill_data_rf", "rf_skill_id", id).FirstOrDefault()?.Int("skill_id") ?? id;
			CheckForm(original);
			levels[original] = level;
			var overrides = rows.GroupBy("unit_skill_data_rf", "skill_id", original);
			int selected = original;
			if (overrides.Length != 0)
			{
				if (prefabs != null)
				{
					prefab ??= prefabs.ReadTree(prefabId);
					foreach (var slot in prefab.Slots)
						if (slot.OverrideSkills.Count > 0 && SlotId(skills, slot) == original)
							RequireOverrides(original, slot, replace);
				}
				if (rows.Find("enemy_ignore_skill_rf", "enemy_id", unit.Id) is null)
					selected = overrides.OrderBy(r => r.Int("min_lv")).LastOrDefault(r => r.Int("min_lv") <= level)?.Int("rf_skill_id") ?? original;
			}
			if (id != original && id != selected) RequireSkill(id, replace);
			if (selected != original) { CheckForm(selected); RequireSkill(original, replace); }
			RequireSkill(selected, replace, action => (summons ??= new()).Add((action, level)));
		}
		foreach (var skill in unit.UnionBurst.Concat(unit.MainSkill)) Select(skill.SkillId, skill.SkillLevel);
		foreach (var skill in unit.ExSkill.Concat(unit.FreeSkill))
			if (skill.SkillId != 0 && skill.SkillLevel > 0)
			{
				CheckForm(skill.SkillId);
				RequireSkill(skill.SkillId, false);
			}

		// UnitCtrl.searchSpSkillLevel uses an enabled evolution before the base level. An
		// initialization rule with no corresponding UB/main skill leaves the default unit level.
		int SpecialLevel(int id)
		{
			if (rows.Find("spskill_lv_initialize_data", "initialize_skill_id", id) is not { } rule) return unit.UnitLevel;
			int parent = rule.Int("base_skill_id");
			if (parent == 0) return unit.UnitLevel;
			int level = levels.GetValueOrDefault(parent);
			if (skills.Int("union_burst") == parent) return levels.GetValueOrDefault(skills.Int("union_burst_evolution"), level);
			if (skills.Int("union_burst_evolution") == parent) return level;
			for (int slot = 1; slot <= 10; slot++)
			{
				int upgraded = slot <= 2 ? skills.Int("main_skill_evolution_" + slot) : 0;
				if (skills.Int("main_skill_" + slot) == parent) return levels.GetValueOrDefault(upgraded, level);
				if (upgraded == parent || slot <= 2 && skills.Int("main_skill_revolution_" + slot) == parent) return level;
			}
			return unit.UnitLevel;
		}
		// UnitActionController stops each special-skill list at its own first empty slot.
		bool regular = true, evolution = true;
		for (int i = 1; i <= 5; i++)
		{
			int special = skills.Int("sp_skill_" + i);
			int evolved = i <= 2 ? skills.Int("sp_skill_evolution_" + i) : 0;
			regular &= special != 0;
			evolution &= evolved != 0;
			if (!regular && !evolution) break;
			int level = SpecialLevel(special);
			if (regular) Select(special, level);
			if (evolution) Select(evolved, level);
		}
		if (unit.UnionBurst.Count > 0) Select(skills.Int("sp_union_burst"), unit.UnionBurst[0].SkillLevel);
		if (summons == null || parameters == null) return;

		// CreateAttackPattern records the evolution of slots 1 and 2 when their loop entries are selected.
		Evolution EvolutionFor(int index)
		{
			int evolved = skills.Int("main_skill_evolution_" + index);
			if (evolved == 0 || levels.GetValueOrDefault(evolved) == 0) return Evolution.NORMAL;
			var pattern = rows.Require("unit_attack_pattern", "pattern_id", UnitUtility.GetDefaultActionPatternId(resourceId));
			for (int i = pattern.Int("loop_start"); i > 0 && i <= pattern.Int("loop_end"); i++)
			{
				// UnitAttackPattern.SetUp appends columns 1..13 and 15..20.
				int column = i < 14 ? i : i + 1;
				int action = pattern.Int("atk_pattern_" + column);
				if (action == 0) break;
				if (action == 1000 + index) return Evolution.EVOLUTION;
			}
			return Evolution.NORMAL;
		}
		foreach (var (action, level) in summons)
		{
			int id = action.Int("action_detail_2");
			bool ally = replace && action.Int("action_detail_3") == (int)Elements.Battle.Core.SummonAction.eSummonSide.OURS;
			if (UnitUtility.IsQuestMonsterUnit(id)) { RequireEnemy(parameters, id, ally); continue; }
			bool equipment = action.Int("action_detail_1") == 3;
			var first = EvolutionFor(1);
			var second = EvolutionFor(2);
			if (!checkedSummons.Add((id, level, (int)unit.PromotionLevel, unit.UnitRarity, unit.BattleRarity, equipment, ally, first, second))) continue;
			var specialIds = Enumerable.Range(1, 5).Select(i => skills.Int("sp_skill_" + i)).ToArray();
			var summon = parameters.CalculateSummon(unit, specialIds, id, level, equipment, first, second);
			RequireUnitSkills(summon.Unique, id, ally, parameters, summon.PrefabId);
		}
	}
}
