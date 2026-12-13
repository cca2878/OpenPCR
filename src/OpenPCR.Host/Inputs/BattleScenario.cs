using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>One PvE party and its own opening, seed and controls.</summary>
public sealed record BattleRound(BattleParty Party, BattleOpening Opening, int Seed, PlayerOperation[]? Operations = null)
{
	internal BattleFormation Formation() => new(Party.Deck, Opening, Seed, Operations);
}
/// <summary>Party IDs select members of this challenge's declared Labyrinth roster.</summary>
public sealed record LabyrinthRound(int[] Party, BattleOpening Opening, int Seed)
{
	internal BattleFormation Formation()
	{
		if (Party is null || Party.Length > 5) throw new InvalidDataException("Labyrinth requires up to five party slots.");
		var slots = new int[5]; Party.CopyTo(slots, 0);
		return new(slots, Opening, Seed);
	}
}

internal sealed record BattleFormation(int[] Party, BattleOpening Opening, int Seed, PlayerOperation[]? Operations = null)
{
	internal BattleExecutionInputs Execution() => new(Opening.Auto, Opening.SetUnits.ToArray(), Operations?.ToArray() ?? Array.Empty<PlayerOperation>());
	internal void Validate(string name, IEnumerable<int>? roster = null, bool allowEmpty = false, bool allowSupport = false)
	{
		if (Party is null || Opening is null || Operations?.Any(op => op is null) == true) throw new InvalidDataException("A battle requires Party and Opening.");
		Opening.Validate();
		if (Party.Length != 5 || Party.Any(id => id < 0) || !allowSupport && Party.Contains(1))
			throw new InvalidDataException(name + " needs five slots; 0 is empty" + (allowSupport ? " and 1 selects a training support." : "."));
		var units = Party.Where(id => id != 0).ToArray();
		if (!allowEmpty && units.Length == 0) throw new InvalidDataException(name + " requires at least one unit.");
		if (units.Distinct().Count() != units.Length) throw new InvalidDataException(name + " repeats a unit.");
		if (roster is not null)
			foreach (int missing in units.Except(roster)) throw new InvalidDataException(name + " unit is not supplied: " + missing);
		if (Opening.SetUnits.Distinct().Count() != Opening.SetUnits.Length || Opening.SetUnits.Except(units).Any())
			throw new InvalidDataException(name + ": Opening.SetUnits must be distinct members of the party.");
	}
}

/// <summary>One independently seeded PvP duel. AUTO and empty SET/operations follow from the mode.</summary>
public sealed record ArenaDuel(BattleParty Attackers, BattleParty Defenders, int Seed, int Speed)
{
	internal BattleFormation Formation() => new(Attackers.Deck, new(true, Speed, Array.Empty<int>()), Seed);
}

/// <summary>A playable challenge in a single mode. Validate checks its structure without opening resources.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Mode")]
[JsonDerivedType(typeof(ClanBattleRequest), "ClanBattle")]
[JsonDerivedType(typeof(ArenaRequest), "Arena")]
[JsonDerivedType(typeof(GrandArenaRequest), "GrandArena")]
[JsonDerivedType(typeof(LabyrinthRequest), "Labyrinth")]
public abstract record BattleScenario(BattlePlayer Player, BattleDeviceSettings Settings)
{
	internal abstract int BattleCount { get; }
	public void Validate()
	{
		if (Player is null || Settings is null)
			throw new InvalidDataException("A battle requires account inputs and device settings.");
		Player.Validate();
		Settings.Validate();
		ValidateMode();
	}
	internal abstract void ValidateMode();
}

public enum ClanBattleMode { Clan, Trial }

public sealed record ClanBattleStage(int ClanBattleId, int Phase, int OrderNum, ClanBattleMode Mode,
	int? LapNum = null, ClanBossHpInput? BossHp = null, bool QuadSpeed = false, bool InfinityHp = false, int? LimitTime = null)
{
	internal bool IsTrial => Mode == ClanBattleMode.Trial;
	internal void Validate()
	{
		if (!Enum.IsDefined(Mode) || ClanBattleId <= 0 || Phase <= 0 || OrderNum is < 1 or > 5 || LapNum is <= 0 || LimitTime is <= 0)
			throw new InvalidDataException("Invalid clan battle mode, period, phase, order_num, lap_num or limit_time.");
		if (IsTrial && (BossHp is not null || QuadSpeed || LapNum is not null || LimitTime is not null))
			throw new InvalidDataException("A trial takes neither lap_num, boss_hp, limit_time nor quad_speed.");
		if (!IsTrial && InfinityHp) throw new NotSupportedException("Infinity HP is supported only in a trial.");
		if (BossHp is { } hp && (hp.MaxHp <= 0 || hp.CurrentHp <= 0 || hp.CurrentHp > hp.MaxHp))
			throw new InvalidDataException("ClanBattle boss_hp requires 0 < current_hp <= max_hp.");
	}
}

public sealed record ClanBattleRequest(BattlePlayer Player, BattleDeviceSettings Settings, ClanBattleStage ClanBattle, BattleRound Battle) : BattleScenario(Player, Settings)
{
	/// <summary>Team maps supplied for this request's period. A null value uses the deployed masterdata.</summary>
	public ClanBattleMap? Map { get; init; }

	internal override int BattleCount => 1;
	internal override void ValidateMode()
	{
		if (ClanBattle is null || Battle?.Party is null) throw new InvalidDataException("Clan battle context and party are required.");
		ClanBattle.Validate();
		if (Map is { } map && map.ClanBattleId != ClanBattle.ClanBattleId)
			throw new InvalidDataException("Explicit clan map period differs from the requested period.");
		foreach (var unit in Battle.Party.Characters) unit.Validate();
		if (!ClanBattle.IsTrial && Battle.Party.Support is not null) throw new NotSupportedException("Clan battle support is unavailable.");
		Battle.Formation().Validate("Party", allowSupport: ClanBattle.IsTrial);
	}
}

public enum LabyrinthUnitSource { Player = 1, Npc = 2 }
public sealed record LabyrinthMember(BattleCharacter Character, LabyrinthUnitSource Source);
public sealed record LabyrinthContext(int QuestId, int Difficulty, int AlphaRupee, LabyrinthMember[] Roster,
	LabyrinthRelicInput[] Relics, int[] EnhanceNodes, LabyrinthExState? StartState = null)
{
	/// <summary>Other account-owned characters required by a supplied account context, including owned versions of recruited NPCs.</summary>
	public BattleCharacter[] OtherOwned { get; init; } = [];
	internal IEnumerable<BattleCharacter> AccountUnits => Roster.Where(m => m.Source == LabyrinthUnitSource.Player).Select(m => m.Character).Concat(OtherOwned);
}

public sealed record LabyrinthRequest(BattlePlayer Player, BattleDeviceSettings Settings, LabyrinthContext Labyrinth, LabyrinthRound[] Battles) : BattleScenario(Player, Settings)
{
	internal override int BattleCount => Battles.Length;
	internal override void ValidateMode()
	{
		if (Labyrinth is null || Battles is not { Length: >= 1 and <= 3 } || Battles.Any(b => b is null))
			throw new InvalidDataException("Labyrinth requires its context and one to three parties.");
		var roster = Labyrinth.Roster;
		if (roster is null || roster.Any(m => m?.Character is null || !Enum.IsDefined(m.Source)) ||
			roster.Select(m => m.Character.Id).Distinct().Count() != roster.Length || Labyrinth.OtherOwned is null ||
			Labyrinth.OtherOwned.Any(c => c is null) || Labyrinth.Relics is null || Labyrinth.Relics.Any(r => r is null) || Labyrinth.EnhanceNodes is null)
			throw new InvalidDataException("Invalid Labyrinth roster or mode inputs.");
		var accountIds = Labyrinth.AccountUnits.Select(c => c.Id).ToArray();
		if (accountIds.Distinct().Count() != accountIds.Length) throw new InvalidDataException("Duplicate Labyrinth account character.");
		foreach (var unit in roster.Select(m => m.Character).Concat(Labyrinth.OtherOwned)) unit.Validate();
		for (int i = 0; i < Battles.Length; i++)
		{
			Battles[i].Formation().Validate($"Battles[{i}].Party", roster.Select(m => m.Character.Id), allowEmpty: i > 0);
		}
	}
}

/// <summary>The opposing player and all defenders in a single arena battle.</summary>
public sealed record ArenaOpponent(int TeamLevel, BattleParty Party, RawTeamEnhance? Enhancements = null);

public abstract record ArenaChallenge(BattlePlayer Player, BattleDeviceSettings Settings) : BattleScenario(Player, Settings)
{
	internal abstract int DefenderLevel { get; }
	internal abstract RawTeamEnhance? DefenderEnhancements { get; }
	internal abstract ArenaDuel DuelAt(int index);
	internal override void ValidateMode() => ArenaRequestValidation.Validate(this);
}
public sealed record ArenaRequest(BattlePlayer Player, BattleDeviceSettings Settings, BattleParty Party, ArenaOpponent Opponent,
	int Seed, int Speed) : ArenaChallenge(Player, Settings)
{
	internal override int BattleCount => 1;
	internal override int DefenderLevel => Opponent?.TeamLevel ?? 0;
	internal override RawTeamEnhance? DefenderEnhancements => Opponent?.Enhancements;
	internal override ArenaDuel DuelAt(int index) => index == 0 ? new(Party, Opponent.Party, Seed, Speed) : throw new ArgumentOutOfRangeException(nameof(index));
}
public sealed record GrandArenaRequest(BattlePlayer Player, BattleDeviceSettings Settings, int OpponentTeamLevel, ArenaDuel[] Battles,
	RawTeamEnhance? OpponentEnhancements = null) : ArenaChallenge(Player, Settings)
{
	internal override int BattleCount => Battles?.Length ?? 0;
	internal override int DefenderLevel => OpponentTeamLevel;
	internal override RawTeamEnhance? DefenderEnhancements => OpponentEnhancements;
	internal override ArenaDuel DuelAt(int index) => Battles[index];
}
