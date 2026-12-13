using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Resolve standard playable skill slots against one deployed master database during preparation.</summary>
internal sealed class CharacterSkillCatalog(GrowthMasterData master)
{
	private ILookup<int, GrowthMasterData.Row>? variants;
	private RawSkill Slot(int id, int level, int index)
	{
		variants ??= master.Rows("unit_skill_data_rf").ToLookup(r => r.Int("skill_id"));
		var rf = variants[id].Where(r => r.Int("min_lv") <= level).OrderBy(r => r.Int("min_lv")).LastOrDefault();
		return new(rf?.Int("rf_skill_id") ?? id, level, index);
	}

	internal (IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>, IReadOnlyList<RawSkill>) Resolve(BattleCharacter character, CharacterSkills.Levels levels)
	{
		var row = master.Require("unit_skill_data", ("unit_id", character.Id));
		int burst = row.Int("union_burst");
		if (burst <= 0) throw new InvalidDataException($"Character {character.Id} has no standard Union Burst.");
		int evolvedBurst = row.Int("union_burst_evolution");
		if (character.Rarity >= 6 && evolvedBurst > 0) burst = evolvedBurst;

		RawSkill[] Group(string prefix, int count, IReadOnlyList<int>? perSlot)
		{
			var result = new List<RawSkill>();
			int last = 0;
			for (int i = 0; i < count; i++)
			{
				int id = row.Int(prefix + "_" + (i + 1));
				if (id == 0)
				{
					if (perSlot is not null && i < perSlot.Count && perSlot[i] != 0)
						throw new InvalidDataException($"Character {character.Id} has no {prefix} slot {i + 1}.");
					continue;
				}
				if (perSlot is not null && i >= perSlot.Count) throw new InvalidDataException($"Missing level for character {character.Id} {prefix} slot {i + 1}.");
				if (prefix == "main_skill" && i < 2 && i < character.UniqueEquipment.Length && character.UniqueEquipment[i].IsSlot)
				{
					int evolved = row.Int("main_skill_evolution_" + (i + 1));
					if (evolved > 0) id = evolved;
				}
				result.Add(Slot(id, perSlot?[i] ?? levels.UnionBurst, i));
				last = i + 1;
			}
			if (perSlot is not null && perSlot.Count != last) throw new InvalidDataException($"Wrong number of {prefix} levels for character {character.Id}.");
			return result.ToArray();
		}
		return (new[] { Slot(burst, levels.UnionBurst, 0) }, Group("main_skill", 10, levels.Main), Group("ex_skill", 5, levels.Ex));
	}
}
