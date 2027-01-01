using System;
using System.Linq;
using Elements;
using Elements.Battle.Core;

internal static class BattleStaticTests
{
	internal static void Run(Action<bool, string> check)
	{
		var categories = new[]
		{
			eBattleCategory.INVASION_SINGLE, eBattleCategory.INVASION_SINGLE_REHEARSAL,
			eBattleCategory.INVASION_TRIPLE, eBattleCategory.INVASION_TRIPLE_REHEARSAL,
			eBattleCategory.HUNT_QUEST, eBattleCategory.HUNT_QUEST_REHEARSAL,
			eBattleCategory.EMPRESS_LOSING_BATTLE, eBattleCategory.EMPRESS_BOSS_BATTLE
		};
		check(BattleDefine.BattleBgmDic.Count == 70 && BattleDefine.BattleBgmDic.Keys.TakeLast(categories.Length).SequenceEqual(categories)
			&& categories.All(category => BattleDefine.BattleBgmDic[category] == null),
			"Battle categories with no assigned BGM must keep their entries in registration order.");
		check(SkillDefine.SkillActionTypeDictionary.Count == 122 && SkillDefine.ProtectEnableDic.Count == 122
			&& SkillDefine.SkillActionTypeDictionary.Keys.All(SkillDefine.ProtectEnableDic.ContainsKey),
			"Skill action and protection tables must cover the same action IDs.");
		check(!SkillDefine.ProtectEnableDic[eActionType.FORCE_CHANGE_SPEED] && SkillDefine.ProtectEnableDic[eActionType.CHANGE_SPEED],
			"Forced and ordinary speed changes must use different protection flags.");
		check(SkillDefine.SkillActionTypeDictionary[eActionType.TRANSCEND_DAMAGE] == typeof(TranscendDamageAction)
			&& !SkillDefine.ProtectEnableDic[eActionType.TRANSCEND_DAMAGE], "Action 132 lost its handler or gained protection.");
	}
}
