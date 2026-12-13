using System;

namespace OpenPCR.Host;

public static class BattleRunner
{
	/// <summary>Run the battles needed to decide a v2 request, subject to its per-battle frame budget.</summary>
	public static BattleRunResult Run(BattleRequest request, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
		=> BattleSequence.Run(request, options, progress, clock);
	/// <summary>Run the battles needed to decide a v3 document, subject to its per-battle frame budget.</summary>
	public static BattleResultDocument Run(BattleDocument document, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
		=> BattleSequence.Run(document, options, progress, clock);
	/// <summary>Run the prepared wave with its original controls and read its settlement.</summary>
	public static BattleWaveResult Run(PreparedBattle battle, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var session = BattleSession.Create(battle, options, progress, clock: clock);
		session.RunToEnd();
		return session.ReadEntry();
	}

	/// <summary>Run one battle from explicit prepared products.</summary>
	public static BattleResult Run(PreparedBattleInputs input, BattleRunOptions options, BattleExecutionInputs? execution = null, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var session = BattleSession.Create(input, options, execution, progress, clock: clock);
		session.RunToEnd(); return session.ReadBattleResult();
	}
}
