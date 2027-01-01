using System;
using System.Linq;
using Elements;

namespace OpenPCR.Growth;

public sealed partial class GrowthCalculator
{
	internal const int UnrankedLabyrinthNpcLimit = 3;

	/// <summary>Declared NPC: retain its explicit server bonus and rebuild the unclamped Labyrinth product.</summary>
	[global::OpenPCR.Migration("7c6a0bea-79e6-40c2-ab88-fda720c1bbd2")]
	[global::OpenPCR.Migration("71735a06-c41c-4ae5-9ee4-4455fa6ef98b")]
	public PreparedUnit CalculateLabyrinthNpc(RawUnit npc, RawStatusShort? bonus)
		=> CalculateLabyrinthNpc(npc, bonus, 0);

	[global::OpenPCR.Migration("452e42a3-b869-4d61-bfb5-eaf3682b3f18")]
	[global::OpenPCR.Migration("9c9847a0-b11d-4c1d-9062-417b9de9d1e0")]
	internal PreparedUnit CalculateLabyrinthNpc(RawUnit npc, RawStatusShort? bonus, int connectRankLimit)
	{
		_ = ActiveInput;
		ArgumentNullException.ThrowIfNull(npc);
		npc.Validate();
		var data = npc.ToNative();
		if (connectRankLimit != 0)
		{
			int expected = LabyrinthNpcRankLimit(npc.Id);
			if (connectRankLimit != UnrankedLabyrinthNpcLimit || connectRankLimit != expected)
				throw new OutOfBoundaryException($"Labyrinth NPC {npc.Id} ConnectRankLimit {connectRankLimit} (first cap {expected})");
			RuntimeBinding.Set(data, nameof(UnitData.ConnectRankLimit), connectRankLimit);
		}
		if (bonus is not null) data.SetBonusParam(bonus.ToNative());
		// Native addUnit and UnitParameter(UnitData) publish UniqueData without
		// UpdateLimitedUnitData. In particular, a Native NPC can have null CbExEquipSlot.
		CalcParamAndSkill(data);
		var sibling = CopyForGrowth(data);
		CalcParamAndSkill(sibling);
		var metadata = master.Require("unit_data", ("unit_id", Conversion(data.Id, data.UnitRarity)));
		// Both slots of the common DTO carry detached, unclamped NPC products.
		return new(data, sibling, Prepare(data, true), Prepare(sibling, true), metadata.Int("prefab_id"));
	}

	[global::OpenPCR.Migration("8291f706-4362-445c-ad73-0b1ebc30861b")]
	[global::OpenPCR.Migration("29ed7690-295d-42b5-ae2d-f02182f3e49d")]
	private int LabyrinthNpcRankLimit(int unitId)
	{
		var entry = master.Require("labyrinth_npc_unit_data", "unit_id", unitId);
		var recipe = master.Require("labyrinth_npc_unit_enhance_data", "enhance_id", entry.Int("enhance_id"));
		int rank = recipe.Int("connect_rank");
		if (rank != 0 || recipe.Int("unique_equipment_1_is_ex") != 0)
			throw new OutOfBoundaryException($"Labyrinth NPC {unitId} recipe with Connect Rank or specialized equipment");

		// FindFromRank selects the first cap at or above the actual rank.
		return master.Rows("connect_rank_limit_common").Select(row => row.Int("max_rank"))
			.Where(cap => cap >= rank).DefaultIfEmpty(0).Min();
	}

	/// <summary>
	/// The rarity-6 conversion copy of a Labyrinth NPC. Native MightConvertRarity6Unit publishes the copy through
	/// UnitParameter(UnitData) without UpdateLimitedUnitData, so the copy is the same unclamped product as
	/// <c>CalculateLabyrinthNpc</c> under the converted identity. Null when the NPC has no conversion.
	/// </summary>
	public (UnitData Limited, OpenPCR.PreparedUnitInputs Inputs)? CalculateConvertedLabyrinthNpc(UnitData unique)
	{
		ArgumentNullException.ThrowIfNull(unique);
		int converted = Conversion(unique.Id, unique.UnitRarity);
		if (converted == (int)unique.Id) return null;
		var copy = CopyForGrowth(unique); copy.SetId(converted);
		CalcParamAndSkill(copy);
		return (copy, Prepare(copy, true));
	}
}
