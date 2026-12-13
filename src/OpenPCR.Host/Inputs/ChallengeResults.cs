using System.Collections.Generic;

namespace OpenPCR.Host;

/// <summary>Common observations plus the mode's settlement once the wave has completed.</summary>
public record BattleReport<TSettlement>(int Index, BattleResult Battle, TSettlement? Settlement) where TSettlement : BattleSettlement
{
	internal static BattleReport<TSettlement> From(BattleWaveResult entry) => new(entry.Index, entry.Battle, (TSettlement?)entry.Settlement);
}

/// <summary>Score counts completed waves, including the two waves of an undecided match.</summary>
public sealed record GrandArenaResult(BattleSequenceStatus Status, IReadOnlyList<BattleReport<ArenaWaveSettlement>> Battles, ArenaMatchScore Score);

public abstract record LabyrinthSettlement : BattleSettlement;
public sealed record LabyrinthPartyResult(int Index, BattleResult Battle, LabyrinthSettlement? Settlement, LabyrinthExState? Next)
	: BattleReport<LabyrinthSettlement>(Index, Battle, Settlement);
public sealed record LabyrinthChallengeResult(BattleSequenceStatus Status, IReadOnlyList<LabyrinthPartyResult> Battles, LabyrinthExFinishRequest? Outcome);
