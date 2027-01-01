using System;
using System.Collections.Generic;

namespace OpenPCR;

/// <summary>Check a selected skill or action, never the deployment's entire resource catalog.</summary>
public static class SkillInputValidation
{
	public const int SlotCount = 20;

	public static void RequireSlots(int skillId, IReadOnlyList<int> actionIds, IReadOnlyList<int> dependedIds)
	{
		for (int i = 10; i < actionIds.Count; i++)
		{
			if (actionIds[i] != 0)
				throw new OutOfBoundaryException($"skill_data skill_id={skillId}, action_{i + 1}={actionIds[i]}");
			if (dependedIds[i] != 0)
				throw new OutOfBoundaryException($"skill_data skill_id={skillId}, depend_action_{i + 1}={dependedIds[i]}");
		}
	}

	// These are skill_action codes. The same detail has unrelated meanings on different actions.
	public static void RequireAction(int actionId, int actionType, int detail1, double value3)
	{
		string? unsupported = (actionType, detail1) switch
		{
			(3, 5) => "parabolic knock",
			(134, _) => "FOLLOW_UP_DAMAGE",
			(9, 12) => "STACKABLE_SLIP",
			(13, 2) => "BERSERK",
			(17, 15) => "SLIP_DAMAGE_FOR_ENEMY",
			(98, 1) => "ENERGY_DAMAGE_REDUCE_LIMIT",
			(10 or 38 or 50 or 115, 210) => "DEBUFF_ENHANCE",
			(23 or 28, >= 750 and <= 766) => "barrier IfType",
			(23, 1700) when NativeNumeric.ToInt32(value3) == 210 => "DEBUFF_ENHANCE",
			(28, 1700) when IfForAllParameter(value3) == 210 => "DEBUFF_ENHANCE",
			_ => null
		};
		if (unsupported is not null)
			throw new OutOfBoundaryException($"skill_action action_id={actionId}, action_type={actionType}, action_detail_1={detail1} ({unsupported})");
	}

	// IfForAll uses BattleUtil.DoubleToInt, while IfForChildren converts VALUE_3 directly.
	private static int IfForAllParameter(double value)
	{
		int rounded = NativeNumeric.ToInt32(value >= 0 ? Math.Ceiling(value) : Math.Floor(value));
		return Math.Abs(rounded - value) < Math.Max(1e-14 * Math.Max(Math.Abs(value), Math.Abs((double)rounded)), 2.220446049250313e-16)
			? rounded : NativeNumeric.ToInt32(value);
	}
}
