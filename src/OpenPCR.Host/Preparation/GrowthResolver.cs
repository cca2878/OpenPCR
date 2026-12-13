using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// Expands declarations (<see cref="CharacterDeclaration"/>, Max team level and stories) into explicit growth from one
/// deployed master database. A declaration reads only values above it, so the order is fixed: team level → level-cap
/// stage → level, rarity and rank → equipment, unique equipment, EX equipment → skills, and the characters → stories.
/// The limits follow the client: the team level cap is the experience_team row count minus one (UserUtil.GetMaxTeamLevel),
/// a character's cap is its side's team level plus the stage's increase_level_limit (UnitUtility.GetUnitLimitLevel),
/// unique equipment uses CalcUniqueEquipmentMaxEnhanceLevel and needs rank 7 (GetUniqueEquipSlotNum), and skill slots
/// open by rank (unlock_skill_data). Explicit values are kept as given.
/// </summary>
public sealed class GrowthResolver : IDisposable
{
	/// <summary>Placeholder ID of an equipment slot the rank does not have yet.</summary>
	private const int UnreleasedEquipment = 999999;
	/// <summary>Max EX items are the guild-only gold (rarity 3) item of each category.</summary>
	private const int GuildExRarity = 3;
	/// <summary>GetUniqueEquipSlotNum: no unique equipment slot below rank 7.</summary>
	private const int UniqueEquipmentRank = 7;
	private readonly SqliteConnection? connection;
	private readonly GrowthMasterData master;
	private readonly CharacterSkillCatalog skills;

	internal GrowthResolver(SqliteConnection connection, BattleReleases releases) : this(new GrowthMasterData(connection), releases) => this.connection = connection;
	internal GrowthResolver(GrowthMasterData master, BattleReleases releases)
	{
		ArgumentNullException.ThrowIfNull(releases);
		this.master = master;
		skills = new(master, releases.ChangeRarity);
	}
	public void Dispose() => connection?.Dispose();

	/// <summary>The team level cap: the experience_team row count minus one.</summary>
	public int MaxTeamLevel => master.Rows("experience_team").Count - 1;

	/// <summary>Story IDs, ascending, whose status bonus (chara_story_status chara_id_1..20) reaches one of the characters.</summary>
	public int[] Stories(IEnumerable<BattleCharacter> characters)
	{
		ArgumentNullException.ThrowIfNull(characters);
		return StoriesOf(characters.Select(c => c.Id / 100).ToHashSet());
	}

	/// <summary>
	/// The character a declaration describes. A Max level is <paramref name="teamLevel"/> plus the level-cap stage's
	/// increase; without a team level (a recruited Labyrinth NPC) it is the team level cap plus the increase.
	/// </summary>
	public BattleCharacter Character(CharacterDeclaration declaration, int? teamLevel = null)
	{
		ArgumentNullException.ThrowIfNull(declaration);
		declaration.Validate();
		int id = declaration.Id;
		int stage = declaration.ExceedStage.IsMax ? master.GroupBy("exceed_level_unit", "unit_id", id).Select(r => r.Int("exceed_stage")).DefaultIfEmpty(0).Max() : declaration.ExceedStage.Value;
		int level = declaration.Level.IsMax ? (teamLevel ?? MaxTeamLevel) + LevelCapIncrease(stage) : declaration.Level.Value;
		int rarity = declaration.Rarity.IsMax ? Highest("unit_rarity", "rarity", id) : declaration.Rarity.Value;
		int rank = declaration.Rank.IsMax ? Highest("unit_promotion", "promotion_level", id) : declaration.Rank.Value;
		var unique = UniqueEquipment(id, level, rank, declaration.UniqueEquipment).Select(s => s.ToRaw()).ToArray();
		var characterSkills = declaration.Skills ?? skills.Resolve(id, level, rarity, declaration.BattleRarity, rank, unique, declaration.SkillLevels!);
		return new BattleCharacter(id, level, rarity, rank, characterSkills)
		{
			BattleRarity = declaration.BattleRarity,
			ExceedStage = stage,
			ResistStatusId = declaration.ResistStatusId,
			ResistVariationId = declaration.ResistVariationId,
			UnlockRarity6 = declaration.UnlockRarity6,
			Skin = declaration.Skin,
			Bonus = declaration.Bonus,
			Equipment = Equipment(id, rank, declaration.Equipment).Select(s => s.ToRaw()).ToArray(),
			UniqueEquipment = unique,
			ExEquipment = ExEquipment(id, declaration.ExEquipment).Select(s => s.ToRaw()).ToArray(),
			ClanExEquipment = ExEquipment(id, declaration.ClanExEquipment).Select(s => s.ToRaw()).ToArray()
		};
	}

	/// <summary>
	/// Expand the declarations of a v3 scenario JSON object in place: the player's Max team level and stories, and every
	/// character position (clan parties, arena attackers and defenders, the Labyrinth roster and other owned characters).
	/// </summary>
	internal static void ExpandScenario(JsonObject scenario, GrowthMasterData master, JsonSerializerOptions options)
	{
		if (scenario["Player"] is not JsonObject player) return;
		var releases = player["Releases"]?.Deserialize<BattleReleases>(options) ?? throw new InvalidDataException("Player.Releases is required.");
		var growth = new GrowthResolver(master, releases);
		static bool IsMax(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) && text == MaxOr.Name;
		if (IsMax(player["TeamLevel"])) player["TeamLevel"] = growth.MaxTeamLevel;
		int team = player["TeamLevel"] is JsonValue level && level.TryGetValue(out int parsed) ? parsed : throw new InvalidDataException("Player.TeamLevel must be a whole number or \"Max\".");
		var owned = new List<BattleCharacter>();
		BattleCharacter Expand(JsonNode node, int? teamLevel)
		{
			var declaration = node.Deserialize<CharacterDeclaration>(options) ?? throw new InvalidDataException("A character is null.");
			return growth.Character(declaration, teamLevel);
		}
		void Party(JsonNode? party, int? teamLevel, bool own)
		{
			if (party?["Slots"] is not JsonArray slots) return;
			for (int i = 0; i < slots.Count; i++)
			{
				if (slots[i] is null) continue;
				var character = Expand(slots[i]!, teamLevel);
				if (own) owned.Add(character);
				slots[i] = JsonSerializer.SerializeToNode(character, options);
			}
		}
		switch (scenario["Mode"]?.GetValue<string>())
		{
			case "ClanBattle" or "ClanTrial":
				Party(scenario["Battle"]?["Party"], team, true);
				break;
			case "Arena" or "GrandArena":
				int opponent = scenario["OpponentTeamLevel"]?.GetValue<int>() ?? 0;
				if (scenario["Battles"] is JsonArray duels)
					foreach (var duel in duels) { Party(duel?["Attackers"], team, true); Party(duel?["Defenders"], opponent, false); }
				break;
			case "Labyrinth":
				if (scenario["Labyrinth"] is not JsonObject lab) break;
				if (lab["Roster"] is JsonArray roster)
					foreach (var member in roster.OfType<JsonObject>())
					{
						if (member["Character"] is not { } node) continue;
						bool own = member["Source"]?.GetValue<string>() == nameof(LabyrinthUnitSource.Player);
						var character = Expand(node, own ? team : null);
						if (own) owned.Add(character);
						member["Character"] = JsonSerializer.SerializeToNode(character, options);
					}
				if (lab["OtherOwned"] is JsonArray others)
					for (int i = 0; i < others.Count; i++)
					{
						if (others[i] is null) continue;
						var character = Expand(others[i]!, team);
						owned.Add(character);
						others[i] = JsonSerializer.SerializeToNode(character, options);
					}
				break;
		}
		if (IsMax(player["ReadStoryIds"])) player["ReadStoryIds"] = JsonSerializer.SerializeToNode(growth.Stories(owned), options);
	}

	/// <summary>UnitData.IncreaseLevelCap: 0 at stage 0, otherwise the stage's increase_level_limit.</summary>
	private int LevelCapIncrease(int stage) => stage == 0 ? 0 : master.Require("exceed_level_stage", "exceed_stage", stage).Int("increase_level_limit");

	private int Highest(string table, string column, int id) => master.GroupBy(table, "unit_id", id) is { Length: > 0 } rows ? rows.Max(r => r.Int(column))
		: throw new InvalidDataException($"Character {id} has no {table} rows.");

	/// <summary>A Max list is the rank's six slots, each released item equipped at its highest level and each unreleased slot empty.</summary>
	private MaxList<EquipmentSlot> Equipment(int id, int rank, MaxList<EquipmentSlot> declared)
	{
		if (!declared.IsMax && !declared.Any(s => s.HasDeclarations)) return declared;
		GrowthMasterData.Row? promotion = null;
		int RankItem(int index)
		{
			if (index >= 6) throw new InvalidDataException($"Character {id} has six equipment slots; slot {index + 1} cannot be Max.");
			promotion ??= master.Require("unit_promotion", "unit_id", id, "promotion_level", rank);
			return promotion.Int("equip_slot_" + (index + 1));
		}
		var slots = declared.IsMax
			? Enumerable.Range(0, 6).Select(i => new EquipmentSlot(MaxOr.Max, RankItem(i) is not (0 or UnreleasedEquipment), MaxOr.Max)).ToArray()
			: declared.ToArray();
		return slots.Select((slot, index) =>
		{
			if (!slot.HasDeclarations) return slot;
			int item = slot.Id.IsMax ? RankItem(index) : slot.Id.Value;
			if (!slot.EnhancementLevel.IsMax) return slot with { Id = item };
			if (!slot.IsSlot) return slot with { Id = item, EnhancementLevel = 0, EnhancementPt = 0 };
			if (item is 0 or UnreleasedEquipment) throw new InvalidDataException($"Character {id} equipment slot {index + 1} has no item to enhance.");
			int itemPromotion = master.Require("equipment_data", "equipment_id", item).Int("promotion_level");
			var top = master.GroupBy("equipment_enhance_data", "promotion_level", itemPromotion).MaxBy(r => r.Int("equipment_enhance_level"));
			return slot with { Id = item, EnhancementLevel = top?.Int("equipment_enhance_level") ?? 0, EnhancementPt = top?.Int("total_point") ?? 0 };
		}).ToArray();
	}

	/// <summary>A Max list is every unique equipment of the character, equipped with level and rank Max; none below rank 7.</summary>
	private MaxList<UniqueEquipmentSlot> UniqueEquipment(int id, int level, int rank, MaxList<UniqueEquipmentSlot> declared)
	{
		if (!declared.IsMax && !declared.Any(s => s.HasDeclarations)) return declared;
		var owned = master.GroupBy("unit_unique_equipment", "unit_id", id);
		var slots = declared.IsMax
			? rank < UniqueEquipmentRank ? [] : owned.OrderBy(r => r.Int("equip_slot")).Select(_ => new UniqueEquipmentSlot(MaxOr.Max, true, MaxOr.Max) { Rank = MaxOr.Max }).ToArray()
			: declared.ToArray();
		var enhance = master.Rows("unique_equipment_enhance_data");
		return slots.Select((slot, index) =>
		{
			if (!slot.HasDeclarations) return slot;
			int number = index + 1;
			int item = slot.Id.IsMax ? owned.FirstOrDefault(r => r.Int("equip_slot") == number)?.Int("equip_id")
				?? throw new InvalidDataException($"Character {id} has no unique equipment slot {number}.") : slot.Id.Value;
			if (!slot.EnhancementLevel.IsMax && !slot.Rank.IsMax) return slot with { Id = item };
			var levels = enhance.Where(r => r.Int("equip_slot") == number).ToArray();
			int uniqueRank, uniqueLevel;
			if (!slot.Rank.IsMax)
			{
				// MasterUniqueEquipmentEnhanceData.LimitLevel: the rank's highest level, at least 1.
				uniqueRank = slot.Rank.Value;
				uniqueLevel = Math.Max(1, levels.Where(r => r.Int("rank") == uniqueRank).Select(r => r.Int("enhance_level")).DefaultIfEmpty(1).Max());
			}
			else if (!slot.EnhancementLevel.IsMax)
			{
				uniqueLevel = slot.EnhancementLevel.Value;
				uniqueRank = levels.FirstOrDefault(r => r.Int("enhance_level") == uniqueLevel)?.Int("rank")
					?? (uniqueLevel <= levels.Min(r => r.Int("enhance_level")) ? 1 : throw new InvalidDataException($"Unique equipment slot {number} has no level {uniqueLevel}."));
			}
			else if (number == 1)
			{
				uniqueRank = master.GroupBy("unique_equipment_rankup", "equip_id", item).Where(r => level >= r.Int("unit_level"))
					.Select(r => r.Int("unique_equip_rank") + 1).DefaultIfEmpty(0).Max();
				if (uniqueRank == 0) throw new InvalidDataException($"Character {id} at level {level} cannot rank up unique equipment {item}.");
				uniqueLevel = Math.Max(1, levels.Where(r => r.Int("rank") == uniqueRank).Select(r => r.Int("enhance_level")).DefaultIfEmpty(1).Max());
			}
			else
			{
				var top = levels.MaxBy(r => r.Int("enhance_level")) ?? throw new InvalidDataException($"No unique equipment level for slot {number}.");
				uniqueLevel = top.Int("enhance_level"); uniqueRank = top.Int("rank");
			}
			int points = levels.FirstOrDefault(r => r.Int("enhance_level") == uniqueLevel)?.Int("total_point") ?? 0;
			return slot with { Id = item, EnhancementLevel = uniqueLevel, Rank = uniqueRank, EnhancementPt = points };
		}).ToArray();
	}

	/// <summary>A Max list is the character's three EX categories with Max item and points and no sub-status.</summary>
	private MaxList<ExEquipmentSlot> ExEquipment(int id, MaxList<ExEquipmentSlot> declared)
	{
		if (!declared.IsMax && !declared.Any(s => s.HasDeclarations)) return declared;
		var categories = master.Find("unit_ex_equipment_slot", "unit_id", id);
		if (declared.IsMax && categories is null) return Array.Empty<ExEquipmentSlot>();
		var slots = declared.IsMax
			? Enumerable.Range(0, 3).Select(_ => new ExEquipmentSlot(0, MaxOr.Max, MaxOr.Max, Array.Empty<RawExSubStatus>())).ToArray()
			: declared.ToArray();
		return slots.Select((slot, index) =>
		{
			if (!slot.HasDeclarations) return slot;
			if (slot.SerialId != 0) throw new InvalidDataException($"Character {id} EX slot {index + 1} names inventory serial {slot.SerialId}; Max needs a direct item.");
			int item;
			if (slot.ExEquipmentId.IsMax)
			{
				if (categories is null || index >= 3) throw new InvalidDataException($"Character {id} has no EX slot {index + 1}.");
				int category = categories.Int("slot_category_" + (index + 1));
				var items = master.Rows("ex_equipment_data").Where(r => r.Int("category") == category && r.Int("rarity") == GuildExRarity && r.Int("clan_battle_equip_flag") == 1).ToArray();
				if (items.Length != 1) throw new InvalidDataException($"EX category {category} has {items.Length} guild gold items.");
				item = items[0].Int("ex_equipment_id");
			}
			else item = slot.ExEquipmentId.Value;
			if (!slot.EnhancementPt.IsMax) return slot with { ExEquipmentId = item };
			int rarity = master.Require("ex_equipment_data", "ex_equipment_id", item).Int("rarity");
			int points = master.GroupBy("ex_equipment_enhance_data", "rarity", rarity).Select(r => r.Int("total_point")).DefaultIfEmpty(0).Max();
			return slot with { ExEquipmentId = item, EnhancementPt = points };
		}).ToArray();
	}

	/// <summary>Story IDs, ascending, whose chara_id_1..20 include one of the characters.</summary>
	private int[] StoriesOf(HashSet<int> charas)
	{
		var rows = master.Rows("chara_story_status");
		return rows.Where(r => Enumerable.Range(1, 20).Any(i => charas.Contains(r.Int("chara_id_" + i))))
			.Select(r => r.Int("story_id")).Distinct().Order().ToArray();
	}
}
