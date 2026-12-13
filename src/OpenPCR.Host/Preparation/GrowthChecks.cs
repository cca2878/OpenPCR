using System;
using System.Collections.Generic;
using System.Linq;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>A growth value outside what the game allows. Checks report; preparation and runs never require them to pass.</summary>
/// <param name="Subject">"Player", or "Character" and its ID with its side.</param>
/// <param name="Field">The member, with the slot index for lists.</param>
public sealed record GrowthFinding(string Subject, string Field, string Message);

/// <summary>Game limits on explicit growth, the same rules <see cref="GrowthResolver"/> uses for Max.</summary>
internal sealed class GrowthChecks(GrowthMasterData master)
{
	private const int UnreleasedEquipment = 999999;
	private const int UniqueEquipmentRank = 7;
	private readonly List<GrowthFinding> findings = new();

	internal static IReadOnlyList<GrowthFinding> Check(BattleScenario scenario, GrowthMasterData master)
	{
		var checks = new GrowthChecks(master);
		int team = scenario.Player.TeamLevel;
		checks.Player(scenario.Player);
		void Party(BattleParty party, int? teamLevel, string side) { foreach (var c in party.Characters) checks.Character(c, teamLevel, side); }
		switch (scenario)
		{
			case ClanChallenge clan: Party(clan.Battle.Party, team, "player"); break;
			case ArenaChallenge arena:
				foreach (var b in arena.Battles) { Party(b.Attackers, team, "player"); Party(b.Defenders, arena.OpponentTeamLevel, "opponent"); }
				break;
			case LabyrinthRequest lab:
				foreach (var m in lab.Labyrinth.Roster) checks.Character(m.Character, m.Source == LabyrinthUnitSource.Player ? team : null, m.Source == LabyrinthUnitSource.Player ? "player" : "NPC");
				foreach (var c in lab.Labyrinth.OtherOwned) checks.Character(c, team, "player");
				break;
		}
		return checks.findings.AsReadOnly();
	}

	private int MaxTeamLevel => master.Rows("experience_team").Count - 1;
	private void Report(string subject, string field, string message) => findings.Add(new(subject, field, message));

	private void Player(BattlePlayer player)
	{
		// Read stories include stories without a status bonus; only the team level has a limit.
		if (player.TeamLevel > MaxTeamLevel) Report("Player", "TeamLevel", $"{player.TeamLevel} is above the team level cap {MaxTeamLevel}.");
	}

	private void Character(BattleCharacter c, int? teamLevel, string side)
	{
		string who = $"Character {c.Id} ({side})";
		int id = c.Id, level = c.Level, rarity = c.Rarity, rank = c.Rank, stage = c.ExceedStage;
		int maxStage = master.GroupBy("exceed_level_unit", "unit_id", id).Select(r => r.Int("exceed_stage")).DefaultIfEmpty(0).Max();
		if (stage > maxStage) Report(who, "ExceedStage", $"{stage} is above the character's highest stage {maxStage}.");
		int cap = (teamLevel ?? MaxTeamLevel) + (stage == 0 || stage > maxStage ? 0 : master.Require("exceed_level_stage", "exceed_stage", stage).Int("increase_level_limit"));
		if (level > cap) Report(who, "Level", $"{level} is above the level cap {cap} (team level {(teamLevel?.ToString() ?? "cap " + MaxTeamLevel)}, stage {stage}).");
		int maxRarity = master.GroupBy("unit_rarity", "unit_id", id).Select(r => r.Int("rarity")).DefaultIfEmpty(0).Max();
		if (rarity > maxRarity) Report(who, "Rarity", $"{rarity} is above the character's highest rarity {maxRarity}.");
		if (c.BattleRarity != 0 && (c.BattleRarity > rarity || rarity != 5)) Report(who, "BattleRarity", $"{c.BattleRarity} applies only to a 5-star character, up to its rarity.");
		int maxRank = master.GroupBy("unit_promotion", "unit_id", id).Select(r => r.Int("promotion_level")).DefaultIfEmpty(0).Max();
		if (rank > maxRank) Report(who, "Rank", $"{rank} is above the character's highest rank {maxRank}.");
		else Equipment(who, id, rank, c.Equipment);
		Unique(who, id, level, rank, c.UniqueEquipment);
		Ex(who, id, c.ExEquipment, "ExEquipment", clan: false);
		Ex(who, id, c.ClanExEquipment, "ClanExEquipment", clan: true);
		Skills(who, level, rank, c.Skills);
	}

	private void Equipment(string who, int id, int rank, RawEquipSlot[] slots)
	{
		if (slots.Length > 6) Report(who, "Equipment", $"{slots.Length} slots; a rank has six.");
		var row = master.Find("unit_promotion", "unit_id", id, "promotion_level", rank);
		for (int i = 0; i < Math.Min(slots.Length, 6); i++)
		{
			var slot = slots[i]; string field = $"Equipment[{i}]";
			int expected = row?.Int("equip_slot_" + (i + 1)) ?? 0;
			if (slot.Id != expected) Report(who, field, $"Item {slot.Id} is not rank {rank}'s item {expected}.");
			if (!slot.IsSlot) continue;
			if (slot.Id is 0 or UnreleasedEquipment) { Report(who, field, "An unreleased slot is equipped."); continue; }
			var item = master.Find("equipment_data", "equipment_id", slot.Id);
			if (item is null) { Report(who, field, $"Item {slot.Id} does not exist."); continue; }
			int top = master.GroupBy("equipment_enhance_data", "promotion_level", item.Int("promotion_level")).Select(r => r.Int("equipment_enhance_level")).DefaultIfEmpty(0).Max();
			if (slot.EnhancementLevel > top) Report(who, field, $"Enhancement level {slot.EnhancementLevel} is above the item's highest {top}.");
		}
	}

	private void Unique(string who, int id, int level, int rank, RawEquipSlot[] slots)
	{
		var owned = master.GroupBy("unit_unique_equipment", "unit_id", id);
		if (slots.Length > owned.Length) Report(who, "UniqueEquipment", $"{slots.Length} slots; the character has {owned.Length}.");
		var enhance = master.Rows("unique_equipment_enhance_data");
		for (int i = 0; i < Math.Min(slots.Length, owned.Length); i++)
		{
			var slot = slots[i]; string field = $"UniqueEquipment[{i}]"; int number = i + 1;
			int item = owned.FirstOrDefault(r => r.Int("equip_slot") == number)?.Int("equip_id") ?? 0;
			if (slot.Id != item) Report(who, field, $"Item {slot.Id} is not the slot's unique equipment {item}.");
			if (!slot.IsSlot) continue;
			if (rank < UniqueEquipmentRank) Report(who, field, $"Unique equipment is equipped below rank {UniqueEquipmentRank}.");
			var levels = enhance.Where(r => r.Int("equip_slot") == number).ToArray();
			int uniqueRank = slot.Rank, uniqueLevel = slot.EnhancementLevel;
			if (number == 1)
			{
				int maxRank = master.GroupBy("unique_equipment_rankup", "equip_id", item).Where(r => level >= r.Int("unit_level")).Select(r => r.Int("unique_equip_rank") + 1).DefaultIfEmpty(0).Max();
				if (uniqueRank > maxRank) Report(who, field, $"Rank {uniqueRank} is above {maxRank}, the highest the character's level {level} allows.");
			}
			int limit = Math.Max(1, levels.Where(r => r.Int("rank") == uniqueRank).Select(r => r.Int("enhance_level")).DefaultIfEmpty(1).Max());
			if (uniqueLevel > limit) Report(who, field, $"Level {uniqueLevel} is above rank {uniqueRank}'s highest level {limit}.");
		}
	}

	private void Ex(string who, int id, RawExEquipSlot[] slots, string name, bool clan)
	{
		if (slots.Length > 3) Report(who, name, $"{slots.Length} slots; a character has three.");
		var categories = master.Find("unit_ex_equipment_slot", "unit_id", id);
		for (int i = 0; i < slots.Length; i++)
		{
			var slot = slots[i]; string field = $"{name}[{i}]";
			if (slot.ExEquipmentId == 0) continue;
			var item = master.Find("ex_equipment_data", "ex_equipment_id", slot.ExEquipmentId);
			if (item is null) { Report(who, field, $"EX item {slot.ExEquipmentId} does not exist."); continue; }
			if (categories is not null && i < 3 && item.Int("category") != categories.Int("slot_category_" + (i + 1)))
				Report(who, field, $"EX item {slot.ExEquipmentId} is not of the slot's category {categories.Int("slot_category_" + (i + 1))}.");
			if (clan && item.Int("clan_battle_equip_flag") != 1) Report(who, field, $"EX item {slot.ExEquipmentId} is not a guild item.");
			int top = master.GroupBy("ex_equipment_enhance_data", "rarity", item.Int("rarity")).Select(r => r.Int("total_point")).DefaultIfEmpty(0).Max();
			if (slot.SerialId == 0 && slot.EnhancementPt > top) Report(who, field, $"Enhancement points {slot.EnhancementPt} are above the rarity's {top}.");
		}
	}

	private void Skills(string who, int level, int rank, CharacterSkills skills)
	{
		void Group(string name, IReadOnlyList<RawSkill> entries, int location)
		{
			for (int i = 0; i < entries.Count; i++)
			{
				var skill = entries[i];
				if (skill.SkillLevel > level) Report(who, $"Skills.{name}[{i}]", $"Skill level {skill.SkillLevel} is above the character level {level}.");
				if (skill.SkillLevel > 0 && master.Find("unlock_skill_data", "unlock_skill", location + i) is { } unlock && rank < unlock.Int("promotion_level"))
					Report(who, $"Skills.{name}[{i}]", $"The slot opens at rank {unlock.Int("promotion_level")}.");
			}
		}
		Group("UnionBurst", skills.UnionBurst, 101);
		Group("Main", skills.Main, 201);
		Group("Ex", skills.Ex, 301);
	}
}
