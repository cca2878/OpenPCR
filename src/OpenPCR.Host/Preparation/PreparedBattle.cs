namespace OpenPCR.Host;

/// <summary>Single-use pre-Awake products and the opening controls prepared for the same battle.</summary>
public record PreparedBattle(PreparedBattleInputs Inputs, BattleExecutionInputs Execution);
