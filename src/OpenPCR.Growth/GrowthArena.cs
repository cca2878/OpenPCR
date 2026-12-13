using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	internal PreparedArenaUnit PrepareArenaAttacker(int unitId)
		=> PrepareArenaUnit(PrepareOwnedGrowth(unitId));

	internal PreparedArenaUnit PrepareArenaDefender(RawUnit received, RawStatusShort? bonus)
	{
		received.Validate();
		var data = received.ToNative();
		if (bonus is not null) data.SetBonusParam(bonus.ToNative());
		CalcParamAndSkill(data);
		return PrepareArenaUnit(data);
	}

	private PreparedArenaUnit PrepareArenaUnit(UnitData data)
	{
		int battleId = Conversion(data.Id, data.UnitRarity);
		int prefabId = master.Require("unit_data", ("unit_id", battleId)).Int("prefab_id");
		return new(data, Prepare(data, true), battleId, prefabId);
	}
}
