using System;
using System.Collections.Generic;
using System.Linq;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	private static readonly string[] LabyrinthEnemyIdColumns = ["enemy_id_1", "enemy_id_2", "enemy_id_3", "enemy_id_4", "enemy_id_5"];
	private static readonly string[] LabyrinthExecTimingColumns = ["exec_timing_1", "exec_timing_2", "exec_timing_3", "exec_timing_4", "exec_timing_5"];
	private static readonly string[] LabyrinthEffectIdColumns = ["effect_id_1", "effect_id_2", "effect_id_3", "effect_id_4", "effect_id_5"];

	/// <summary>Native node/relic formulas and selection, using the complete declared ownership set.</summary>
	[global::OpenPCR.Migration("c08b6357-3e7a-4448-b816-aad8dac08ed8")]
	[global::OpenPCR.Migration("b94fd26b-aeba-4a0a-a984-20433c547c9b")]
	[global::OpenPCR.Migration("187d77af-3f83-487f-bdd0-61ad2aca74b4")]
	[global::OpenPCR.Migration("363a3a38-4838-480e-8e90-28d9ff017f94")]
	[global::OpenPCR.Migration("66a2b521-ff11-4a76-a2af-a3c5342d132e")]
	[global::OpenPCR.Migration("05a3644c-e621-409e-8b74-2643f7ab59fe")]
	[global::OpenPCR.Migration("6432b5f4-24af-4935-8ed3-5b36c257913b")]
	[global::OpenPCR.Migration("66312200-ac61-46b6-81f0-3a9ac6c36d26")]
	[global::OpenPCR.Migration("d87054d0-107f-4cc7-afb7-a3a6cdbb0778")]
	[global::OpenPCR.Migration("cad9ab32-b541-4297-b4b8-cb31711cf7b7")]
	[global::OpenPCR.Migration("8bc15a46-66b4-4cba-aaa6-525d0f1e427d")]
	[global::OpenPCR.Migration("f4b29f95-a0fc-4361-af96-ed09c35dc5a4")]
	[global::OpenPCR.Migration("e597e41e-bb58-4bd6-9679-c1c2daa375f5")]
	public PreparedLabyrinthProducts PrepareLabyrinthMode(LabyrinthGrowthContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		_ = ActiveInput;
		_ = master.Require("labyrinth_difficulty_data", "difficulty", context.Difficulty);
		var difficulty = master.Require("labyrinth_difficulty_enemy_data", "difficulty", context.Difficulty);
		var difficultyIds = new List<int>(5); var timings = new List<int>(5);
		for (int i = 0; i < 5; i++)
		{
			int enemyId = difficulty.Int(LabyrinthEnemyIdColumns[i]);
			if (enemyId != 0) { difficultyIds.Add(enemyId); timings.Add(unchecked((byte)difficulty.Int(LabyrinthExecTimingColumns[i]))); }
		}
		var targetValues = new Dictionary<int, int>(40) { [1] = context.OwnedUnits.Count, [30] = context.AlphaRupee };
		Span<int> roleCounts = stackalloc int[10];
		Span<int> talentCounts = stackalloc int[10];
		foreach (var unit in context.OwnedUnits)
		{
			int role = unchecked((byte)master.Require("unit_role_data", "unit_id", unit.UnitId).Int("unit_role_id"));
			if ((uint)role < 10) roleCounts[role]++;
			var rows = master.GroupBy("unit_talent", "unit_id", unit.UnitId);
			int seenTalents = 0;
			for (int i = 0; i < rows.Length; i++)
			{
				int talent = rows[i].Int("talent_id");
				if ((uint)talent < 10) seenTalents |= 1 << talent;
			}
			for (int t = 0; t < 10; t++)
				if ((seenTalents & (1 << t)) != 0) talentCounts[t]++;
		}
		for (int role = 0; role < 10; role++) targetValues.Add(10 + role, roleCounts[role]);
		for (int talent = 0; talent < 10; talent++) targetValues.Add(20 + talent, talentCounts[talent]);
		var marks = new Dictionary<int, int>(); var active = new List<int>(); var passiveRows = new List<GrowthMasterData.Row>();
		foreach (var owned in context.Relics)
		{
			var row = master.Require("labyrinth_relic", "relic_id", owned.RelicId);
			int mark = row.Int("relic_mark_id"); marks[mark] = unchecked(marks.GetValueOrDefault(mark) + row.Int("relic_mark_count"));
			int group = row.Int("effect_group_id");
			var groupRow = master.Require("labyrinth_relic_effect_group", "effect_group_id", group);
			bool hasActive = false;
			for (int i = 0; i < 5; i++)
			{
				int effectId = groupRow.Int(LabyrinthEffectIdColumns[i]);
				if (effectId == 0) continue;
				var effect = master.Require("labyrinth_relic_effect", "effect_id", effectId);
				var effectType = (LabyrinthDefine.eRelicEffectType)effect.Int("effect_type");
				if (effectType == LabyrinthDefine.eRelicEffectType.BATTLE_SKILL) hasActive = true;
				else if (effectType == LabyrinthDefine.eRelicEffectType.BATTLE_PASSIVE_PARAM) passiveRows.Add(effect);
			}
			if (owned.Enable != 0 && hasActive) active.Add(group);
		}
		// Every mark threshold row is visited in the loaded Native table order; thresholds can stack.
		var markGroups = new List<int>();
		var markEffectRows = master.Rows("labyrinth_relic_mark_effect");
		for (int i = 0; i < markEffectRows.Count; i++)
		{
			var row = markEffectRows[i];
			if (marks.GetValueOrDefault(row.Int("relic_mark_id")) >= row.Int("trigger_count")) markGroups.Add(row.Int("effect_group_id"));
		}
		var catalog = master.GetOrAddLabyrinthCatalog(BuildLabyrinthCatalog);
		foreach (int mark in catalog.RequiredMarkIds) targetValues[unchecked(100 + mark)] = marks.GetValueOrDefault(mark);
		// Resource actions can explicitly request a mark not present on any owned relic.
		foreach (int type in catalog.Action127TargetTypes) targetValues[type] = marks.GetValueOrDefault(unchecked(type - 100));
		var passive = new Dictionary<eParamType, long>();
		foreach (var row in passiveRows)
		{
			var type = (eParamType)row.Int("effect_value_1"); int value = row.Int("effect_value_2"); int countType = row.Int("effect_value_3");
			if (countType != 0)
			{
				int count = countType >= 100 ? marks.GetValueOrDefault(countType - 100)
					: targetValues.TryGetValue(countType, out int known) ? known
					: throw new InvalidOperationException("Invalid Labyrinth target type: " + countType);
				// Native multiplies two Int32 values and sign-extends the product for the Int64 accumulator.
				value = unchecked(value * Math.Min(count, row.Int("effect_value_4")));
			}
			passive[type] = unchecked(passive.GetValueOrDefault(type) + value);
		}
		var reinforcement = new Dictionary<eParamType, long>();
		foreach (int id in context.ReinforcementNodes)
		{
			int effect = master.Require("labyrinth_enhance_node", "node_id", id).Int("effect_id");
			var row = master.Require("labyrinth_enhance_data", "effect_id", effect);
			var effectType = (LabyrinthDefine.eReinforcementType)row.Int("effect_type");
			if (effectType == LabyrinthDefine.eReinforcementType.STATUS_UP) Add((eParamType)row.Int("effect_value_1"), row.Int("effect_value_2"));
			else if (effectType == LabyrinthDefine.eReinforcementType.ATTRIBUTE_BONUS) Add(eParamType.TALENT_BONUS, row.Int("effect_value_1"));
		}
		void Add(eParamType type, int value) => reinforcement[type] = unchecked(reinforcement.GetValueOrDefault(type) + value);
		return new(new PreparedLabyrinthInputs(context.Difficulty, difficultyIds, timings, active, markGroups, targetValues), reinforcement, passive);
	}
	private GrowthMasterData.CachedLabyrinthCatalog BuildLabyrinthCatalog()
	{
		var markIds = new HashSet<int>();
		var relicRows = master.Rows("labyrinth_relic");
		for (int i = 0; i < relicRows.Count; i++) markIds.Add(relicRows[i].Int("relic_mark_id"));
		var markEffectRows = master.Rows("labyrinth_relic_mark_effect");
		for (int i = 0; i < markEffectRows.Count; i++) markIds.Add(markEffectRows[i].Int("relic_mark_id"));
		var action127Types = new HashSet<int>();
		var actionRows = master.Rows("skill_action");
		for (int i = 0; i < actionRows.Count; i++)
		{
			var row = actionRows[i];
			if (row.Int("action_type") != 127) continue;
			int type = NativeNumeric.ToInt32(row.Double("action_value_1"));
			if (type >= 100) action127Types.Add(type);
		}
		return new(markIds.ToArray(), action127Types.ToArray());
	}
	/// <summary>Prepare the actors selected by the explicit Labyrinth quest and difficulty, including its hidden relic actor.</summary>
	public PreparedParameterProducts PrepareLabyrinthParameters(int category, int questId, int difficulty)
	{
		if (category is not (59 or 60)) throw new ArgumentOutOfRangeException(nameof(category));
		_ = master.Require("labyrinth_difficulty_data", "difficulty", difficulty);
		_ = master.Require("labyrinth_quest_data", "quest_id", questId);
		var ids = new List<int> { 770999901 };
		var difficultyRow = master.Require("labyrinth_difficulty_enemy_data", "difficulty", difficulty);
		for (int i = 0; i < 5; i++)
		{
			int enemyId = difficultyRow.Int(LabyrinthEnemyIdColumns[i]);
			if (enemyId != 0) ids.Add(enemyId);
		}
		var extraRows = master.GroupBy("extra_effect_data", "target_value_1", questId);
		for (int r = 0; r < extraRows.Length; r++)
		{
			var row = extraRows[r];
			if (row.Int("content_type") != category || row.Int("target_value_2") != 0) continue;
			for (int i = 0; i < 5; i++)
			{
				int enemyId = row.Int(LabyrinthEnemyIdColumns[i]);
				if (enemyId != 0) ids.Add(enemyId);
			}
		}
		var enemies = ids.Distinct().Select(id => master.Find("enemy_parameter", "enemy_id", id) is not null ? CalculateEnemy(id) : CalculateLabyrinthEnemy(id)).ToArray();
		return PrepareParameters(new[] { questId }, enemies, allowLabyrinth: true);
	}
}
