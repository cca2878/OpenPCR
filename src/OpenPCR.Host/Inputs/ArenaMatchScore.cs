using System;
using System.Collections.Generic;
using System.IO;
using Elements;

namespace OpenPCR.Host;

/// <summary>Score of executed arena waves, always from the attacker's perspective. No HP, TP or RNG crosses a PJJC wave.</summary>
public sealed class ArenaMatchScore
{
	public int AttackerWins { get; }
	public int DefenderWins { get; }
	public bool Completed { get; }
	public int NextWaveNumber => !Completed ? AttackerWins + DefenderWins + 1 : throw new InvalidOperationException("Arena match already decided.");

	private ArenaMatchScore(int attackers, int defenders, bool completed)
	{
		AttackerWins = attackers;
		DefenderWins = defenders;
		Completed = completed;
	}

	/// <summary>Fold ordinary terminal results in wave order. JJC stops after one; PJJC stops at the first two wins on either side.</summary>
	public static ArenaMatchScore FromResults(eBattleCategory category, IReadOnlyList<eBattleResult> results)
	{
		ArgumentNullException.ThrowIfNull(results);
		int target = category switch { eBattleCategory.ARENA => 1, eBattleCategory.GRAND_ARENA => 2, _ => throw new ArgumentOutOfRangeException(nameof(category)) };
		int attackers = 0, defenders = 0;
		foreach (var result in results)
		{
			if (attackers == target || defenders == target) throw new InvalidDataException("Extra wave after arena match was decided.");
			if (result == eBattleResult.WIN) attackers++;
			else if (result is eBattleResult.LOSE or eBattleResult.TIME_OVER) defenders++;
			else throw new InvalidDataException("Arena wave is not an ordinary win, loss or timeout: " + result);
		}
		return new(attackers, defenders, attackers == target || defenders == target);
	}
}
