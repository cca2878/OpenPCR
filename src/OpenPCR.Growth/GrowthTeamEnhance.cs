using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Elements;
using Elements.Data;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	[global::OpenPCR.Migration("fdecc669-0309-4fa8-87de-6d36a754e65f")]
	[global::OpenPCR.Migration("f564b7c2-6d00-46c6-92a7-19b4d4d6007a")]
	[global::OpenPCR.Migration("22f51c9d-9df4-4e0c-af0b-e52f799bb94c")]
	[global::OpenPCR.Migration("4353b432-451e-4eed-84cc-8ae24c366506")]
	[global::OpenPCR.Migration("04bbafc2-894a-4f1b-8406-83d566dcc94a")]
	[global::OpenPCR.Migration("4cafc488-5eb1-4a7f-9eb3-d9a7a2c3f77e")]
	[global::OpenPCR.Migration("226314b4-a508-4913-9be9-6684d8944dee")]
	[global::OpenPCR.Migration("128dc4e2-5418-483d-8114-cd201a1b4100")]
	[global::OpenPCR.Migration("fe20dcd1-eadc-4ea2-9dd8-f148846fea9b")]
	[global::OpenPCR.Migration("78cea6cd-668b-4352-a355-46a7c6bc02c9")]
	[global::OpenPCR.Migration("db1249b4-082b-4806-9e7d-a1fa0fe9218c")]
	[global::OpenPCR.Migration("c8aa9575-785d-497f-9461-ff4c71165948")]
	public TeamEnhanceParameter? CalculateTeam(bool enemy = false)
	{
		var team = enemy ? ActiveInput.EnemyTeam : ActiveInput.Team;
		if (team is null) return null;
		var pki = team.PrincessKnight;
		var levels = new Dictionary<int, int>();
		var buffs = new Dictionary<int, Dictionary<eParamType, int>>();
		var roles = new Dictionary<int, Dictionary<UnitRoleDefine.eRoleParamType, int>>();
		if (pki is not null)
		{
			foreach (var info in pki.TalentLevels)
			{
				long point = info.TotalPoint;
				// CalcTalentLevel searches in descending order and returns level zero on a miss.
				var row = master.Rows("experience_talent_level").OrderByDescending(r => r.Int("talent_level")).FirstOrDefault(r => r.Long("total_point") <= point) ?? master.Find("experience_talent_level", ("talent_level", 0));
				levels.Add(info.TalentId, row?.Int("total_enhance_value") ?? 0);
			}
			var nodes = master.Rows("talent_skill_node");
			int minPage = nodes.Min(node => node.Int("page_num"));
			var latestInfos = pki.LastEnhancedPageNodes.ToArray();
			int latestPage = GetTalentSkillLatestPageNum(latestInfos, minPage);
			var completed = nodes.Where(node => node.Int("page_num") < latestPage).OrderBy(node => node.Int("page_num")).ToArray();
			foreach (var talent in master.Rows("talent"))
			{
				int id = talent.Int("talent_id"); var result = new Dictionary<eParamType, int>();
				foreach (var node in completed) AddNode(result, node, -1, id, "talent", wholePage: true);
				foreach (var info in latestInfos)
				{
					var node = master.Find("talent_skill_node", ("node_id", info.NodeId));
					if (node is not null) AddNode(result, node, info.EnhanceLevel, id, "talent");
				}
				var latestInfo = pki.TeamSkillLatestNode;
				if (latestInfo is not null)
				{
					var latest = master.Find("team_skill_node", ("node_id", latestInfo.NodeId));
					if (latest is not null)
					{
						foreach (var node in master.Rows("team_skill_node")) if (node.Int("pos_y") < latest.Int("pos_y")) AddNode(result, node, -1, id, "team");
						AddNode(result, latest, latestInfo.EnhanceLevel, id, "team");
					}
				}
				buffs.Add(id, result);
			}
		}
		foreach (var info in team.Roles)
		{
			int role = info.UnitRoleId; var result = new Dictionary<UnitRoleDefine.eRoleParamType, int>();
			if (info.SlotLevels.Count != 4 || info.EnhanceLevels.Count != 4) throw new InvalidDataException("Unit role requires four slot and enhance levels: " + role);
			for (int slot = 1; slot <= 4; slot++)
			{
				if (info.EnhanceLevels[slot - 1] == -1) continue;
				var mastery = master.Rows("unit_role_mastery_id").FirstOrDefault(row => row.Int("unit_role_id") == role && row.Int("slot_id") == slot)
					?? throw new InvalidDataException($"Missing mastery for role {role}, slot {slot}.");
				int slotLevel = unchecked((ushort)info.SlotLevels[slot - 1]);
				int enhanceLevel = unchecked((byte)info.EnhanceLevels[slot - 1]);
				var row = master.Require("unit_role_mastery_enhance_data", "mastery_id", mastery.Int("mastery_id"), "slot_level", slotLevel, "enhance_level", enhanceLevel);
				for (int i = 1; i <= 2; i++)
				{
					int type = row.Int("role_param_type_" + i);
					if (type != 0) Add(result, (UnitRoleDefine.eRoleParamType)type, row.Int("enhance_value_" + i));
				}
			}
			roles.Add(role, result);
		}
		var output = new TeamEnhanceParameter(null, null, true);
		RuntimeBinding.Set(output, "talentLevelParameter", levels);
		RuntimeBinding.Set(output, "knightEnhanceBuffParameter", buffs);
		RuntimeBinding.Set(output, "roleBuffParameter", roles);
		return output;
	}
	[global::OpenPCR.Migration("e41eb363-755c-4f81-96ae-a1096284ae37")]
	private int GetTalentSkillLatestPageNum(RawSkillNode[] infos, int minPage)
	{
		// Native FirstOrDefault reads the first node, even for a synthetic mixed-page list.
		return infos.Length == 0 ? minPage : master.Find("talent_skill_node", ("node_id", infos[0].NodeId))?.Int("page_num") ?? minPage;
	}
	[global::OpenPCR.Migration("df9819fa-4781-42e7-885b-efe698ff6bcd")]
	[global::OpenPCR.Migration("8ee6b47e-5802-47e8-bb01-4abb7cb007e2")]
	[global::OpenPCR.Migration("ea9585df-017c-4054-95a1-d5075021a57e")]
	[global::OpenPCR.Migration("285b0842-4b54-4675-b397-cfdc114a666b")]
	[global::OpenPCR.Migration("18975a58-97c0-4baf-ad8c-c730407d2a05")]
	private void AddNode(Dictionary<eParamType, int> result, GrowthMasterData.Row node, int level, int talent, string prefix, bool wholePage = false)
	{
		// Node setup appends only positive IDs. Levels index this compact list from one.
		Span<int> levels = stackalloc int[5];
		int count = 0;
		for (int i = 1; i <= 5; i++)
		{
			int id = node.Int("enhance_level_id_" + i);
			if (id > 0) levels[count++] = id;
		}
		if (level == -1) level = count;
		if (level < 1 || level > count) return;
		var row = master.Find(prefix + "_skill_enhance_level", "enhance_level_id", levels[level - 1]);
		if (row is null) return;
		for (int index = 1; index <= 5; index++)
		{
			int enhance = row.Int("enhance_id_" + index);
			var data = master.Find(prefix + "_skill_enhance_data", "enhance_id", enhance);
			if (data is null) continue;
			for (int i = 1; i <= 5; i++)
			{
				int target = data.Int("talent_id_" + i);
				if (target == 0 || target != talent) continue;
				Add(result, (eParamType)data.Int("parameter_type"), data.Int("enhance_value"));
				// WholeWarmUp visits every ID. Individual nodes use HasTalent once.
				if (!wholePage) break;
			}
		}
	}
	private static void Add<T>(Dictionary<T, int> dictionary, T key, int value) where T : notnull => dictionary[key] = unchecked(dictionary.GetValueOrDefault(key) + value);
}
