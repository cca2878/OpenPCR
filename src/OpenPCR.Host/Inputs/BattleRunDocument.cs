using System.Collections.Generic;
using System.Linq;

namespace OpenPCR.Host;

/// <summary>One entry in the v2 result document. The settlement JSON shape follows the request's mode.</summary>
public sealed record BattleRunEntry(int Index, BattleResult Battle, object? Settlement, LabyrinthExState? Next)
{
	internal static BattleRunEntry From(BattleWaveResult wave) => new(wave.Index, wave.Battle, wave.Settlement, wave.Next);
}

/// <summary>Portable openpcr-battle-result/v2 document, also returned by the v2 request overload.</summary>
public sealed record BattleRunResult(string Schema, bool Completed, IReadOnlyList<BattleRunEntry> Battles, object? Outcome)
{
	public const string CurrentSchema = "openpcr-battle-result/v2";
	public static BattleRunResult From(BattleSequenceResult result) =>
		new(CurrentSchema, result.Completed, result.Battles.Select(BattleRunEntry.From).ToArray(), result.Outcome);
}
