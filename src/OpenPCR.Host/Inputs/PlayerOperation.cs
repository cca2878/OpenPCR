using System.Text.Json.Serialization;

namespace OpenPCR.Host;

/// <summary>The counter an operation's At names: the battle frame it acts on (BattleFrame), or the time-limit frame of
/// that battle frame (BattleClock). An operation acts on the first battle frame not earlier than its anchor.</summary>
public enum PlayerOperationAnchor { BattleFrame, BattleClock }

/// <summary>Ordered external AUTO, SET or manual UB input. UnitId is the converted battle identity.</summary>
public sealed record PlayerOperation([property: JsonRequired] PlayerOperationAnchor Anchor,
	[property: JsonRequired] int At, [property: JsonRequired] string Kind, int UnitId = 0, bool Value = false);

/// <summary>A detached view of editable future operations; opening AUTO/SET controls remain in effect. LastApplied* are
/// the counters of the battle frame that last received operations (the opening controls count as frame and clock 0);
/// Minimum* are the earliest anchors that still reach a future battle frame.</summary>
public sealed record PlayerInputState(float StartTime, int LastAppliedBattleFrame, int LastAppliedBattleClock,
	int MinimumBattleFrame, int MinimumBattleClock, int[] PlayerUnitIds, PlayerOperation[] Operations);
