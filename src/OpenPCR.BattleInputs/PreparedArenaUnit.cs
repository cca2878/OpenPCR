using Elements;

namespace OpenPCR.BattleInputs;

/// <summary>Playable PvP unit before battle instance creation. PrefabId includes the rarity conversion; Unique retains the party identity.</summary>
public sealed record PreparedArenaUnit(UnitData Unique, PreparedUnitInputs Inputs, int BattleUnitId, int PrefabId);
