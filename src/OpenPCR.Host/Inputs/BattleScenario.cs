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
[JsonDerivedType(typeof(ClanTrialRequest), "ClanTrial")]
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

/// <summary>The clan boss scene the planner reads, built from either clan scenario.</summary>
internal sealed record ClanBattleStage(int ClanBattleId, int Phase, int OrderNum, bool IsTrial,
	int? LapNum = null, ClanBossHpInput? BossHp = null, bool QuadSpeed = false, bool InfinityHp = false, int? LimitTime = null);

/// <summary>One boss of a clan battle period: the period, phase and boss slot, its party and an optional period map.</summary>
public abstract record ClanChallenge(BattlePlayer Player, BattleDeviceSettings Settings, int ClanBattleId, int Phase, int OrderNum, BattleRound Battle)
	: BattleScenario(Player, Settings)
{
	/// <summary>Team maps supplied for this request's period. A null value uses the deployed masterdata.</summary>
	public ClanBattleMap? Map { get; init; }

	internal abstract ClanBattleStage Stage { get; }
	internal override int BattleCount => 1;
	internal override void ValidateMode()
	{
		if (Battle?.Party is null) throw new InvalidDataException("Clan battle party is required.");
		if (ClanBattleId <= 0 || Phase <= 0 || OrderNum is < 1 or > 5) throw new InvalidDataException("Invalid clan battle period, phase or order number.");
		if (Map is { } map && map.ClanBattleId != ClanBattleId) throw new InvalidDataException("Explicit clan map period differs from the requested period.");
		foreach (var unit in Battle.Party.Characters) unit.Validate();
		ValidateClan();
	}
	private protected abstract void ValidateClan();
}

/// <summary>A clan battle (category 9). LapNum selects the map row; BossHp and LimitTime default to the full boss and the period's limit.</summary>
public sealed record ClanBattleRequest(BattlePlayer Player, BattleDeviceSettings Settings, int ClanBattleId, int Phase, int OrderNum, BattleRound Battle)
	: ClanChallenge(Player, Settings, ClanBattleId, Phase, OrderNum, Battle)
{
	[JsonPropertyOrder(1)] public int? LapNum { get; init; }
	[JsonPropertyOrder(1)] public ClanBossHpInput? BossHp { get; init; }
	[JsonPropertyOrder(1)] public int? LimitTime { get; init; }
	/// <summary>Allow an opening speed of 4. Defaults to false.</summary>
	[JsonPropertyOrder(1)] public bool QuadSpeed { get; init; }

	internal override ClanBattleStage Stage => new(ClanBattleId, Phase, OrderNum, false, LapNum, BossHp, QuadSpeed, false, LimitTime);
	private protected override void ValidateClan()
	{
		if (LapNum is <= 0 || LimitTime is <= 0) throw new InvalidDataException("LapNum and LimitTime must be positive.");
		if (BossHp is { } hp && (hp.MaxHp <= 0 || hp.CurrentHp <= 0 || hp.CurrentHp > hp.MaxHp))
			throw new InvalidDataException("BossHp requires 0 < CurrentHp <= MaxHp.");
		if (Battle.Party.Support is not null) throw new NotSupportedException("Clan battle support is unavailable.");
		Battle.Formation().Validate("Party");
	}
}

/// <summary>The training ground's clan mode (category 32), with an optional training support.</summary>
public sealed record ClanTrialRequest(BattlePlayer Player, BattleDeviceSettings Settings, int ClanBattleId, int Phase, int OrderNum, BattleRound Battle)
	: ClanChallenge(Player, Settings, ClanBattleId, Phase, OrderNum, Battle)
{
	/// <summary>The boss cannot be defeated. Defaults to false.</summary>
	[JsonPropertyOrder(1)] public bool InfinityHp { get; init; }

	internal override ClanBattleStage Stage => new(ClanBattleId, Phase, OrderNum, true, InfinityHp: InfinityHp);
	private protected override void ValidateClan() => Battle.Formation().Validate("Party", allowSupport: true);
}

public enum LabyrinthUnitSource { Player = 1, Npc = 2 }
public sealed record LabyrinthMember(BattleCharacter Character, LabyrinthUnitSource Source)
{
	/// <summary>The first rank cap on an unranked NPC. Omit for player units and products without a cap.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public int ConnectRankLimit { get; init; }

	internal static void ValidateLimit(LabyrinthUnitSource source, int limit)
	{
		if (limit != 0 && (source != LabyrinthUnitSource.Npc || limit != GrowthCalculator.UnrankedLabyrinthNpcLimit))
			throw new NotSupportedException($"ConnectRankLimit (connect_rank_limit) must be zero except for a Labyrinth NPC with limit {GrowthCalculator.UnrankedLabyrinthNpcLimit}.");
	}
}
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
		foreach (var member in roster) LabyrinthMember.ValidateLimit(member.Source, member.ConnectRankLimit);
		var accountIds = Labyrinth.AccountUnits.Select(c => c.Id).ToArray();
		if (accountIds.Distinct().Count() != accountIds.Length) throw new InvalidDataException("Duplicate Labyrinth account character.");
		foreach (var unit in roster.Select(m => m.Character).Concat(Labyrinth.OtherOwned)) unit.Validate();
		for (int i = 0; i < Battles.Length; i++)
		{
			Battles[i].Formation().Validate($"Battles[{i}].Party", roster.Select(m => m.Character.Id), allowEmpty: i > 0);
		}
	}
}

/// <summary>
/// Independently seeded duels against one opponent, whose team level and enhancements apply to every defending party.
/// </summary>
public abstract record ArenaChallenge(BattlePlayer Player, BattleDeviceSettings Settings, int OpponentTeamLevel, ArenaDuel[] Battles)
	: BattleScenario(Player, Settings)
{
	public RawTeamEnhance? OpponentEnhancements { get; init; }
	internal override int BattleCount => Battles?.Length ?? 0;
	internal override void ValidateMode() => ArenaRequestValidation.Validate(this);
}

/// <summary>An arena (JJC) battle: one duel.</summary>
public sealed record ArenaRequest(BattlePlayer Player, BattleDeviceSettings Settings, int OpponentTeamLevel, ArenaDuel[] Battles)
	: ArenaChallenge(Player, Settings, OpponentTeamLevel, Battles);

/// <summary>A grand arena (PJJC) match: two or three duels; the third decides a split.</summary>
public sealed record GrandArenaRequest(BattlePlayer Player, BattleDeviceSettings Settings, int OpponentTeamLevel, ArenaDuel[] Battles)
	: ArenaChallenge(Player, Settings, OpponentTeamLevel, Battles);
