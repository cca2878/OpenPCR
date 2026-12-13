using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using Elements.Data;
using OpenPCR.Host;

internal static class MasterSessionIsolationTests
{
	internal static void Run(string resources, string version)
	{
		using var db = new ResourceDatabases(resources, version);
		using var select = db.Master.CreateCommand();
		select.CommandText = "SELECT s.skill_id FROM skill_data s JOIN skill_action a ON a.action_id=s.action_1 ORDER BY s.skill_id LIMIT 1";
		int id = Convert.ToInt32(select.ExecuteScalar());
		MasterSkillData.SkillData? previous = null;
		List<MasterUnitSkillDataRf.UnitSkillDataRf>? oldGroup = null;
		MasterClanBattle2MapData.ClanBattle2MapData? previousMap = null;
		int actionCount = 0, groupCount = 0, dependency = 0, bossId = 0;
		for (int i = 0; i < 3; i++)
		{
			// A caller keeps the old inspector object after disposing its session.
			if (previous != null) { previous.ActionDataList[0].DependActionId = -12345; previous.ActionDataList.Clear(); }
			oldGroup?.Add(null!);
			if (previousMap != null) previousMap.BossIds[0] = -1;
			using var master = new RuntimeMasterData(db);
			master.LoadBattleTables();
			var skill = master.Manager.masterSkillData.Get(id);
			var group = master.Manager.masterUnitSkillDataRf.GetListWithSkillId(id);
			var maps = master.Manager.masterClanBattle2MapData;
			var map = maps.dictionary.Values.First();
			if (i == 0)
			{
				actionCount = skill.ActionDataList.Count;
				dependency = skill.ActionDataList[0].DependActionId;
				groupCount = group.Count;
				bossId = map.BossIds[0];
			}
			if (ReferenceEquals(previous, skill) || ReferenceEquals(oldGroup, group) || skill.ActionDataList.Count != actionCount ||
				skill.ActionDataList[0].DependActionId != dependency || group.Count != groupCount)
				throw new InvalidOperationException("A retained master row or secondary list changed a later session.");
			if (!ReferenceEquals(skill, master.Manager.masterSkillData.Get(id)) ||
				!ReferenceEquals(skill.ActionDataList[0], master.Manager.masterSkillAction.Get(skill.ActionDataList[0].action_id)) ||
				!ReferenceEquals(group, master.Manager.masterUnitSkillDataRf.GetListWithSkillId(id)))
				throw new InvalidOperationException("Master lookup lost an in-session alias.");
			if (map.BossIds[0] != bossId || !maps.GetListWithClanBattleId(map.clan_battle_id).Any(row => ReferenceEquals(row, map)))
				throw new InvalidOperationException("Clan map projection lost its session-local boss IDs or group membership.");
			if (master.Manager.masterEReduction.dictionary.Values.Any(row => row.DamageTpReduceRateArray != null))
				throw new InvalidOperationException("Damage TP memo survived into a fresh session.");
			UnitUtility.CalcDamageTpReduceRate(150, 20);
			previous = skill;
			oldGroup = group;
			previousMap = map;
		}
	}
}
