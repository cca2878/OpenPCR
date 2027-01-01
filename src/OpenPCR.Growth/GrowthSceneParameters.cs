using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	internal IEnumerable<int> ResourceUnitIds() => master.Rows("skill_action").Where(row => row.Int("action_type") == 15 && row.Int("action_detail_2") < 1000000).Select(row => row.Int("action_detail_2"));
	/// <summary>Enemy product from locked masterdata, with fresh mutable skills and parameter objects.</summary>
	public PreparedUnit CalculateEnemy(int enemyId)
		=> CalculateEnemy(master.Require("enemy_parameter", "enemy_id", enemyId), enemyId);
	/// <summary>Labyrinth enemy/hidden actor product from its dedicated table, before battle initialization.</summary>
	public PreparedUnit CalculateLabyrinthEnemy(int enemyId)
		=> CalculateEnemy(master.Require("labyrinth_enemy_parameter", "enemy_id", enemyId), enemyId);
	[global::OpenPCR.Migration("62a8a62c-f402-4e72-b615-1283f93dbf60")]
	[global::OpenPCR.Migration("6ab0023d-c668-460d-a13c-560452510e9c")]
	[global::OpenPCR.Migration("27061a0f-c131-4e61-91d7-4fc75ed51c76")]
	[global::OpenPCR.Migration("d9eb465f-8755-4f32-ab3b-7b2382cd7019")]
	[global::OpenPCR.Migration("16b02800-4ea1-4d4a-ada7-3f67cc2e06ad")]
	[global::OpenPCR.Migration("891755da-82fe-469a-891d-1fdc5527ac8a")]
	[global::OpenPCR.Migration("618c98d2-832b-4eae-9cf3-eac8be4c0184")]
	private PreparedUnit CalculateEnemy(GrowthMasterData.Row enemy, int enemyId)
	{
		int resourceId = enemy.Int("unit_id");
		var skills = master.Require("unit_skill_data", "unit_id", resourceId);
		var data = new UnitData();
		data.SetId(enemyId); data.SetUnitLevel(enemy.Int("level")); data.SetUnitRarity(enemy.Int("rarity"));
		data.SetPromotionLevel((ePromotionLevel)enemy.Int("promotion_level"));
		data.SetResistStatusId(enemy.Int("resist_status_id")); data.SetResistVariationId(enemy.Int("resist_variation_id"));
		var parameter = new UnitParam();
		parameter.SetBaseParam(Status(type => enemy.Long(Columns[type - 1]))); parameter.SetEquipParam(new StatusParam()); data.SetUnitParam(parameter);
		data.SetMainSkill(Enumerable.Range(1, 10).Where(i => skills.Int("main_skill_" + i) != 0).Select(i => Skill(
			i <= 2 && enemy.Int("unique_equipment_flag_1") >= i ? skills.Int("main_skill_evolution_" + i) : skills.Int("main_skill_" + i), enemy.Int("main_skill_lv_" + i))).ToList());
		data.SetExSkill(Enumerable.Range(1, 5).Where(i => skills.Int("ex_skill_" + i) != 0).Select(i => Skill(skills.Int("ex_skill_" + i), enemy.Int("ex_skill_lv_" + i))).ToList());
		data.SetUnionBurst(skills.Int("union_burst") == 0 ? new List<SkillLevelInfo>() : new List<SkillLevelInfo> { Skill(skills.Int(enemy.Int("rarity") == 6 ? "union_burst_evolution" : "union_burst"), enemy.Int("union_burst_level")) });
		var totals = Prepare(data, false);
		var metadata = master.Find("unit_data", "unit_id", resourceId) ?? master.Require("unit_enemy_data", "unit_id", resourceId);
		return new PreparedUnit(data, CopyForGrowth(data), totals, totals, metadata.Int("prefab_id"));
	}
}
