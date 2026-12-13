using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;

namespace OpenPCR.Host;

/// <summary>Detached, unclamped player units on both sides of one arena wave.</summary>
public sealed class PreparedArenaRoster
{
	public eBattleCategory Category { get; }
	public int WaveNumber { get; }
	public int DefenderTeamLevel { get; }
	public IReadOnlyList<PreparedArenaUnit> Attackers { get; }
	public IReadOnlyList<PreparedArenaUnit> Defenders { get; }
	public ePartyType PartyType => Category == eBattleCategory.ARENA ? ePartyType.ARENA : (ePartyType)((int)ePartyType.GRAND_ARENA_1 + WaveNumber - 1);
	internal int Background => Category == eBattleCategory.ARENA ? 100001 : 100002;
	internal int SystemId => (int)(Category == eBattleCategory.ARENA ? eSystemId.NORMAL_ARENA : eSystemId.GRAND_ARENA);

	public PreparedArenaRoster(eBattleCategory category, int waveNumber, int defenderTeamLevel, IEnumerable<PreparedArenaUnit> attackers, IEnumerable<PreparedArenaUnit> defenders)
	{
		if (category is not (eBattleCategory.ARENA or eBattleCategory.GRAND_ARENA) || waveNumber < 1 || waveNumber > (category == eBattleCategory.ARENA ? 1 : 3))
			throw new InvalidDataException("Invalid prepared arena category or wave number.");
		if (defenderTeamLevel <= 0) throw new InvalidDataException("Invalid arena defender team level.");
		Category = category; WaveNumber = waveNumber; DefenderTeamLevel = defenderTeamLevel;
		Attackers = Array.AsReadOnly(attackers.ToArray()); Defenders = Array.AsReadOnly(defenders.ToArray());
	}

	internal void Validate(BattleDefinition definition, RuntimeMasterData? master)
	{
		if (Attackers.Count is < 1 or > 5 || Defenders.Count is < 1 or > 5) throw new InvalidDataException("Arena needs one to five prepared units on each side.");
		var instances = new HashSet<UnitData>(ReferenceEqualityComparer.Instance);
		foreach (var unit in Attackers.Concat(Defenders))
		{
			if (unit?.Unique is null || unit.Inputs is null || unit.Unique.Id <= 1 || unit.BattleUnitId <= 1 || unit.PrefabId <= 0 || !instances.Add(unit.Unique))
				throw new InvalidDataException("Arena requires distinct unit objects, attribute products and valid identities.");
			if (master is not null && (UnitUtility.GetConversionUnit(unit.Unique.Id, unit.Unique.UnitRarity) != unit.BattleUnitId ||
				master.Manager.masterUnitData.Get(unit.BattleUnitId)?.PrefabId != unit.PrefabId))
				throw new InvalidDataException("Prepared arena conversion or prefab differs from masterdata: " + unit.Unique.Id);
		}
		if (!Attackers.Select(unit => unit.Unique.Id).SequenceEqual(definition.Party.Where(id => id != 0)) ||
			!Defenders.Select(unit => unit.Unique.Id).SequenceEqual(definition.Scene.EnemyIds) || definition.Scene.EnemyIds.Distinct().Count() != Defenders.Count)
			throw new InvalidDataException("Prepared arena units differ from the specified parties.");
	}
}
