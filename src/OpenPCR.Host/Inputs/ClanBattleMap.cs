using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenPCR.Host;

/// <summary>A boss record and its wave group in the deployed masterdata.</summary>
public readonly record struct ClanBattleBossSlot(int BossId, int WaveGroupId);

/// <summary>A team map for one phase and lap range. Bosses are ordered from slot 1 to slot 5.</summary>
public sealed class ClanBattleMapRow
{
	public int Id { get; }
	public int Phase { get; }
	public int LapFrom { get; }
	public int LapTo { get; }
	public int AuraEffect { get; }
	public IReadOnlyList<ClanBattleBossSlot> Bosses { get; }

	/// <param name="lapTo">An inclusive last lap, or -1 for an open-ended range. The (-2, -2) range selects the special opening map.</param>
	public ClanBattleMapRow(int id, int phase, int lapFrom, int lapTo, int auraEffect, IEnumerable<ClanBattleBossSlot> bosses)
	{
		ArgumentNullException.ThrowIfNull(bosses);
		if (id <= 0 || phase <= 0 || auraEffect <= 0)
			throw new InvalidDataException("Clan map row requires positive id, phase and aura effect.");
		if ((lapFrom, lapTo) != (-2, -2) && (lapFrom <= 0 || lapTo != -1 && lapTo < lapFrom))
			throw new InvalidDataException("Invalid clan map lap range.");
		var slots = bosses.ToArray();
		if (slots.Length != 5 || slots.Any(slot => slot.BossId <= 0 || slot.WaveGroupId <= 0))
			throw new InvalidDataException("Clan map row requires five boss slots with positive boss and wave group IDs.");
		Id = id;
		Phase = phase;
		LapFrom = lapFrom;
		LapTo = lapTo;
		AuraEffect = auraEffect;
		Bosses = Array.AsReadOnly(slots);
	}
	[JsonConstructor]
	private ClanBattleMapRow(int id, int phase, int lapFrom, int lapTo, int auraEffect, IReadOnlyList<ClanBattleBossSlot> bosses)
		: this(id, phase, lapFrom, lapTo, auraEffect, (IEnumerable<ClanBattleBossSlot>)bosses) { }
}

/// <summary>Explicit team maps for one clan battle period, used for the lifetime of a single battle session.</summary>
public sealed class ClanBattleMap
{
	public int ClanBattleId { get; }
	public IReadOnlyList<ClanBattleMapRow> Rows { get; }
	public int? StandardLimitTime { get; }

	/// <param name="standardLimitTime">The period's standard battle time in seconds. Required when the deployed masterdata has no period row.</param>
	public ClanBattleMap(int clanBattleId, IEnumerable<ClanBattleMapRow> rows, int? standardLimitTime = null)
	{
		ArgumentNullException.ThrowIfNull(rows);
		if (clanBattleId <= 0 || standardLimitTime is <= 0)
			throw new InvalidDataException("Clan map requires a positive period ID and, when supplied, a positive standard time limit.");
		var snapshot = rows.ToArray();
		if (snapshot.Length == 0 || snapshot.Any(row => row is null) || snapshot.Select(row => row.Id).Distinct().Count() != snapshot.Length)
			throw new InvalidDataException("Clan map requires at least one row and unique map IDs.");
		foreach (var phase in snapshot.GroupBy(row => row.Phase))
		{
			int? previousEnd = null;
			foreach (var row in phase.OrderBy(row => row.LapFrom))
			{
				if (previousEnd == -1 || previousEnd >= row.LapFrom)
					throw new InvalidDataException($"Clan map {clanBattleId} phase {phase.Key} has overlapping lap ranges.");
				previousEnd = row.LapTo;
			}
		}
		ClanBattleId = clanBattleId;
		Rows = Array.AsReadOnly(snapshot);
		StandardLimitTime = standardLimitTime;
	}
	[JsonConstructor]
	private ClanBattleMap(int clanBattleId, IReadOnlyList<ClanBattleMapRow> rows, int? standardLimitTime = null)
		: this(clanBattleId, (IEnumerable<ClanBattleMapRow>)rows, standardLimitTime) { }
}
