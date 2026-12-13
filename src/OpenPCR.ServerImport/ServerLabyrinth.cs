using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPCR.Host;

namespace OpenPCR.ServerImport;

/// <summary>Labyrinth inputs from <c>labyrinth/top</c>, <c>labyrinth/resume</c> and the battle start responses.</summary>
public static class ServerLabyrinth
{
	/// <summary>
	/// The challenge context. The quest is <c>resume.status.quest_id</c> unless given; the roster keeps the server order, USER
	/// members take the account's growth and NPC members their <c>unit_data</c> with its bonus. Owned characters that share an
	/// NPC's ID are added to <see cref="LabyrinthContext.OtherOwned"/>.
	/// </summary>
	public static LabyrinthContext Context(ServerAccount account, ServerResponse top, ServerResponse resume, int? questId = null, LabyrinthExState? startState = null)
	{
		ArgumentNullException.ThrowIfNull(account); ArgumentNullException.ThrowIfNull(top); ArgumentNullException.ThrowIfNull(resume);
		int quest = questId ?? (resume.Require("status").TryGetProperty("quest_id", out var id) && id.GetInt32() > 0
			? id.GetInt32() : throw new InvalidDataException("labyrinth/resume status has no quest; give the quest ID explicitly."));
		var units = resume.Require<LabyrinthUnitInput[]>("unit_list");
		var roster = units.Select(unit => unit.UnitType switch
		{
			1 => new LabyrinthMember(account.Unit(unit.UnitId), LabyrinthUnitSource.Player),
			2 when unit.UnitData is { } data && data.Id == unit.UnitId => new LabyrinthMember(BattleCharacter.FromUnit(data), LabyrinthUnitSource.Npc),
			2 => throw new InvalidDataException("Labyrinth NPC requires unit_data with the same id: " + unit.UnitId),
			_ => throw new InvalidDataException("Labyrinth unit_type must be 1 (USER) or 2 (NPC): " + unit.UnitId)
		}).ToArray();
		var owned = roster.Where(m => m.Source == LabyrinthUnitSource.Npc && account.Units.ContainsKey(m.Character.Id)).Select(m => account.Units[m.Character.Id]).ToArray();
		return new LabyrinthContext(quest, top.Require("difficulty").GetInt32(), resume.Require("alpha_rupee").GetInt32(), roster,
			resume.Require<LabyrinthRelicInput[]>("relic_list"), EnhanceNodes(top), startState)
		{ OtherOwned = owned };
	}

	/// <summary>
	/// The purchased enhancement nodes. The server leaves the field out while none is purchased: 83 of 4000 recorded
	/// labyrinth/top responses had no field and none had an empty list.
	/// </summary>
	internal static int[] EnhanceNodes(ServerResponse top) => top.Optional<int[]>("labyrinth_enhance_node_list") ?? [];

	/// <summary>The account inputs the context needs: its USER members and owned NPC versions decide the EX inventory.</summary>
	public static BattlePlayer Player(ServerAccount account, LabyrinthContext context)
	{
		ArgumentNullException.ThrowIfNull(account); ArgumentNullException.ThrowIfNull(context);
		return account.PlayerFor(context.Roster.Where(m => m.Source == LabyrinthUnitSource.Player).Select(m => m.Character).Concat(context.OtherOwned));
	}

	/// <summary>The seed of a normal or hard battle, from <c>labyrinth/battle_start</c>.</summary>
	public static int Seed(ServerResponse battleStart)
	{
		ArgumentNullException.ThrowIfNull(battleStart);
		return battleStart.Require("seed").GetInt32();
	}

	/// <summary>The <c>seed_list</c> of <c>labyrinth/boss_battle_start</c>: one seed per nonempty party, in party order.</summary>
	public static int[] ExSeeds(ServerResponse bossBattleStart)
	{
		ArgumentNullException.ThrowIfNull(bossBattleStart);
		return bossBattleStart.Require<int[]>("seed_list");
	}

	/// <summary>
	/// EX rounds from <c>labyrinth/boss_battle_start</c>: <c>seed_list</c> has one seed per nonempty party, in party order.
	/// Parties after the last nonempty one are not played and are left out; an empty party before a nonempty one is not supported.
	/// </summary>
	public static LabyrinthRound[] ExRounds(ServerResponse bossBattleStart, IReadOnlyList<(int[] Party, BattleOpening Opening)> parties)
	{
		ArgumentNullException.ThrowIfNull(bossBattleStart); ArgumentNullException.ThrowIfNull(parties);
		var seeds = ExSeeds(bossBattleStart);
		if (parties.Count is < 1 or > 3) throw new InvalidDataException("Labyrinth EX has one to three parties.");
		bool[] nonEmpty = parties.Select(p => p.Party is not null && p.Party.Any(id => id != 0)).ToArray();
		int played = nonEmpty.Count(x => x);
		if (nonEmpty.Skip(played).Any(x => x)) throw new NotSupportedException("An empty EX party before a nonempty one has no known seed assignment.");
		if (seeds.Length != played) throw new InvalidDataException($"boss_battle_start gives {seeds.Length} seeds for {played} nonempty parties.");
		return parties.Take(played).Select((p, i) => new LabyrinthRound(p.Party, p.Opening, seeds[i])).ToArray();
	}
}
