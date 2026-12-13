using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenPCR.Host;

/// <summary>Shared opponent team level and team enhancements; each Battles entry supplies its own defender deck.</summary>
public sealed record ArenaInput(
	[property: JsonRequired, JsonPropertyName("opponent_team_level")] int OpponentTeamLevel,
	[property: JsonPropertyName("versus_unit_role_list")] WireUnitRole[]? Roles = null,
	[property: JsonPropertyName("versus_princess_knight_info")] WirePrincessKnight? Knight = null);

/// <summary>Either the selected arena opponent's arena_deck, or the matching Grand Arena wave_info_list entry.</summary>
public sealed record ArenaDefenseInput(
	[property: JsonPropertyName("arena_deck")] WireUnit[]? ArenaDeck = null,
	[property: JsonPropertyName("wave_num")] int? WaveNum = null,
	[property: JsonPropertyName("seed")] int? Seed = null,
	[property: JsonPropertyName("vs_user_arena_deck")] WireUnit[]? VersusDeck = null);

internal static class ArenaRequestValidation
{
	internal static ArenaDuel Import(BattleEntryInput battle, int index, bool grand, IReadOnlyDictionary<int, WireUnit> owned)
	{
		var opponent = battle.ArenaOpponent ?? throw new InvalidDataException("Arena battle is missing Opponent.");
		if (grand ? opponent.ArenaDeck is not null || opponent.WaveNum != index + 1 || opponent.Seed != battle.Seed
			: opponent.VersusDeck is not null || opponent.WaveNum is not null || opponent.Seed is not null)
			throw new InvalidDataException("Wrong opponent source, wave_num or seed for this arena party.");
		if (battle.Opening is not { Auto: true, SetUnits.Length: 0 } || battle.OperationList.Length != 0)
			throw new InvalidDataException("Arena requires AUTO with no SET or player operations.");
		var deck = (grand ? opponent.VersusDeck : opponent.ArenaDeck) ?? throw new InvalidDataException("Missing arena defender deck.");
		CheckDeck(deck);
		return new(BattleParty.FromDeck(battle.Party, owned), new BattleParty(deck.Select(BattleCharacter.FromUnit).ToArray()), battle.Seed, battle.Opening.Speed);
	}

	internal static void Validate(ArenaChallenge request)
	{
		int count = request.BattleCount;
		if (request.Battles is null || request.OpponentTeamLevel <= 0 || (request is GrandArenaRequest ? count is not (2 or 3) : count != 1))
			throw new InvalidDataException("Arena requires an opponent team level and one JJC or two to three PJJC battles.");
		BattlePlayer.CheckTeam(request.OpponentEnhancements);
		var attackers = new HashSet<int>();
		var defenders = new HashSet<int>();
		for (int index = 0; index < count; index++)
		{
			var battle = request.Battles[index] ?? throw new InvalidDataException("Missing arena duel.");
			if (battle.Attackers is null || battle.Defenders is null || battle.Defenders.SupportSlot.HasValue || !battle.Defenders.Characters.Any())
				throw new InvalidDataException("Arena requires one to five defenders and an attack party.");
			foreach (var c in battle.Attackers.Characters) c.Validate();
			battle.Formation().Validate($"Arena party {index + 1}");
			foreach (var c in battle.Defenders.Characters)
			{
				c.Validate();
				if (c.ExEquipment.Length is not (0 or 3) || c.ExEquipment.Any(slot => slot.SerialId != 0))
					throw new InvalidDataException($"Arena defender {c.Id} requires empty or three direct EX slots.");
			}
			if (battle.Attackers.Characters.Any(c => !attackers.Add(c.Id)) || battle.Defenders.Characters.Any(c => !defenders.Add(c.Id)))
				throw new InvalidDataException("GrandArena repeats a unit on the same side across parties.");
		}
	}

	internal static void CheckDeck(WireUnit[] deck)
	{
		if (deck is null || deck.Length is < 1 or > 5 || deck.Any(unit => unit is null || unit.Id <= 1) || deck.Select(unit => unit.Id).Distinct().Count() != deck.Length)
			throw new InvalidDataException("Arena requires one to five distinct defender units.");
		foreach (var unit in deck)
		{
			if (unit.UnitLevel <= 0 || unit.UnitRarity <= 0 || unit.PromotionLevel <= 0) throw new InvalidDataException("Arena defender level, rarity and promotion must be positive.");
			if (new[] { unit.UnionBurst, unit.MainSkill, unit.ExSkill, unit.FreeSkill }.Any(list => list is null || list.Any(skill => skill is null)) ||
				unit.EquipSlot is null || unit.EquipSlot.Any(slot => slot is null) || unit.UniqueEquipSlot?.Any(slot => slot is null) == true)
				throw new InvalidDataException("Arena defender skills and equip_slot must be supplied.");
			if (unit.ExEquipSlot?.Length is not (null or 0 or 3) || unit.ExEquipSlot?.Any(slot => slot is null || slot.SerialId != 0 || slot.SubStatus?.Any(sub => sub is null) == true) == true)
				throw new InvalidDataException("Arena defender EX slots require an empty list or three direct slots, not attacker inventory serials.");
		}
	}
}
