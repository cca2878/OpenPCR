namespace OpenPCR.Host;

/// <summary>A complete frame boundary immediately before a validated player UB opportunity.</summary>
public sealed record UbDecision(long Id, int TriggerEngineFrame, int[] UnitIds)
{
	/// <summary>The battle frame the decision is for, as its battle log rows and player operation anchors count it.</summary>
	public int BattleFrame { get; init; }
	/// <summary>The remaining time limit in that battle frame, after the frame's own deduction.</summary>
	public float TimeRemaining { get; init; }
}

/// <summary>Search diagnostics are session metadata and do not rewind with battle state.</summary>
public sealed record UbExplorationStatus(bool Enabled, UbDecision? Decision, BattleProgress Progress,
	bool Completed, bool Exhausted, long AutomaticCaptures, long ProbedEngineFrames, long ReplayedEngineFrames);
