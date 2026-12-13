namespace OpenPCR.Host;

/// <summary>Local numeric settlement of a completed battle, specific to its mode.</summary>
public abstract record BattleSettlement
{
	internal abstract BattleSettlement Copy();
}

/// <summary>Final result that belongs to an entire multi-party challenge.</summary>
public abstract record BattleOutcome;
