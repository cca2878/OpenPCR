using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// Expand <see cref="SkillLevels"/> into skill entries against one deployed master database. The evolved Union
/// Burst needs rarity 6 and the evolved EX skills rarity 5, read as the rarity the battle uses: battle_rarity for a
/// 5-star character that set one while rarity change is released, otherwise the rarity.
/// </summary>
internal sealed class CharacterSkillCatalog(GrowthMasterData master, bool changeRarityReleased)
{
	private ILookup<int, GrowthMasterData.Row>? variants;
	private RawSkill Slot(int id, int level, int index)
	{
		variants ??= master.Rows("unit_skill_data_rf").ToLookup(r => r.Int("skill_id"));
		var rf = variants[id].Where(r => r.Int("min_lv") <= level).OrderBy(r => r.Int("min_lv")).LastOrDefault();
		return new(rf?.Int("rf_skill_id") ?? id, level, index);
	}

	/// <summary>The entries of a character whose level, rarity, rank and unique equipment are already concrete.</summary>
	internal CharacterSkills Resolve(int unitId, int characterLevel, int rarity, int battleRarity, int rank, IReadOnlyList<RawEquipSlot> unique, SkillLevels levels)
	{
		levels.Validate();
		var row = master.Require("unit_skill_data", ("unit_id", unitId));
		int burst = row.Int("union_burst");
		if (burst <= 0) throw new InvalidDataException($"Character {unitId} has no standard Union Burst.");
		if (rarity == 5 && changeRarityReleased && battleRarity != 0) rarity = battleRarity;
		int evolvedBurst = row.Int("union_burst_evolution");
		if (rarity >= 6 && evolvedBurst > 0) burst = evolvedBurst;
		int Level(MaxOr<int> level) => level.IsMax ? characterLevel : level.Value;
		// unlock_skill_data: UB 101, main skills 201 + slot, EX skills 301 + slot; a location without a row is always open.
		bool Unlocked(int location) => master.Find("unlock_skill_data", "unlock_skill", location) is not { } unlock || rank >= unlock.Int("promotion_level");

		RawSkill[] Group(string prefix, int count, int location, IReadOnlyList<MaxOr<int>>? perSlot)
		{
			var result = new List<RawSkill>();
			int last = 0;
			for (int i = 0; i < count; i++)
			{
				int id = row.Int(prefix + "_" + (i + 1));
				if (id == 0)
				{
					if (perSlot is not null && i < perSlot.Count && (perSlot[i].IsMax || perSlot[i].Value != 0))
						throw new InvalidDataException($"Character {unitId} has no {prefix} slot {i + 1}.");
					continue;
				}
				if (perSlot is not null && i >= perSlot.Count) throw new InvalidDataException($"Missing level for character {unitId} {prefix} slot {i + 1}.");
				last = i + 1;
				var declared = perSlot?[i] ?? levels.UnionBurst;
				// An explicit per-slot level is kept as given; the default level and Max follow the rank's unlocks.
				if ((perSlot is null || declared.IsMax) && !Unlocked(location + i)) continue;
				if (prefix == "main_skill" && i < 2 && i < unique.Count && unique[i].IsSlot)
				{
					int evolved = row.Int("main_skill_evolution_" + (i + 1));
					if (evolved > 0) id = evolved;
				}
				if (prefix == "ex_skill" && rarity >= 5)
				{
					int evolved = row.Int("ex_skill_evolution_" + (i + 1));
					if (evolved > 0) id = evolved;
				}
				result.Add(Slot(id, Level(declared), i));
			}
			if (perSlot is not null && perSlot.Count != last) throw new InvalidDataException($"Wrong number of {prefix} levels for character {unitId}.");
			return result.ToArray();
		}
		var ub = levels.UnionBurst.IsMax && !Unlocked(101) ? Array.Empty<RawSkill>() : new[] { Slot(burst, Level(levels.UnionBurst), 0) };
		return new CharacterSkills(ub, Group("main_skill", 10, 201, levels.Main), Group("ex_skill", 5, 301, levels.Ex)) { Free = levels.Free.ToArray() };
	}
}
