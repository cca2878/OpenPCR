using System;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle.Core;
using OpenPCR;
using Enhancement = Elements.UnitDefine.eParameterEnhanceType;

internal static class BattleContractTests
{
	internal static void Run(Action<bool, string> check)
	{
		void Reject(Action attempt, string name)
		{
			try { attempt(); check(false, "Accepted " + name); }
			catch (OutOfBoundaryException error) { check(error.Member.Contains(name, StringComparison.Ordinal), error.Message); }
		}

		check((int)BuffParamKind.NONE == 211 && new SealBuffDebuffData().TargetParameter == BuffParamKind.NONE, "Stale seal buff sentinel.");
		check((int)eAbnormalStateCategory.NUM == 82 && eAbnormalStateCategory.END == eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT,
			"The last status category is outside the category dictionary.");
		foreach (var (state, category) in new[] {
			(eAbnormalState.RATIO_SLIP, 74), (eAbnormalState.BERSERK, 75), (eAbnormalState.ALL_FEAR, 76),
			(eAbnormalState.REDUCTION_ATK_DAMAGE, 77), (eAbnormalState.REDUCTION_MGC_DAMAGE, 78),
			(eAbnormalState.REDUCTION_ALL_DAMAGE, 79), (eAbnormalState.STACKABLE_SLIP, 80), (eAbnormalState.ENERGY_DAMAGE_REDUCE_LIMIT, 81) })
			check((int)AbnormalStateUtility.GetAbnormalStateCategory(state) == category, "Wrong status category for " + state);

		var abnormal = (UnitComponentAbnormal)RuntimeHelpers.GetUninitializedObject(typeof(UnitComponentAbnormal));
		foreach (var state in new[] { eAbnormalState.BERSERK, eAbnormalState.STACKABLE_SLIP, eAbnormalState.ENERGY_DAMAGE_REDUCE_LIMIT })
		{
			Reject(() => abnormal.SetAbnormalState(null, state, 1f, null, null), state.ToString());
			Reject(() => abnormal.EnableAbnormalState(state, true), state.ToString());
		}
		Reject(() => abnormal.SetAbnormalState(null, eAbnormalState.POISON, 1f, null, null, _stackMax: 3), "stack max");
		Reject(() => abnormal.SetBuffDebuffWithMultiplyValue(BuffParamKind.DEBUFF_ENHANCE, null, true, null, 1), "DEBUFF_ENHANCE");
		Reject(() => new FollowUpDamageAction(), "134");
		var manager = (Elements.Battle.BattleManager)RuntimeHelpers.GetUninitializedObject(typeof(Elements.Battle.BattleManager));
		Reject(() => manager.InitializeAndUpdateWalkPlayer(null), "InitializeAndUpdateWalkPlayer");

		var first = new ForceHitData(eActionType.SILENCE, [2, 4, 2, -1], 1);
		var second = new ForceHitData(eActionType.SILENCE, [4, 2], 2);
		abnormal.AbnormalStateForceHitData = [first, second];
		check(first.IsEqualWithOtherData(second) && !first.ContainsActionValue(-1), "Force-hit value identity depends on order, duplicates or remaining count.");
		check(!abnormal.TryUseForceHit(eActionType.CHARM, 2) && !abnormal.TryUseForceHit(eActionType.SILENCE, 1), "Force-hit matched a different action or value.");
		check(abnormal.IsForceHit(eActionType.SILENCE, 2) && first.CanUse, "The resistance check consumed a force-hit.");
		check(abnormal.TryUseForceHit(eActionType.SILENCE, 2) && !first.CanUse && second.CanUse, "Each active match must be consumed once.");
		check(abnormal.TryUseForceHit(eActionType.SILENCE, 4) && !second.CanUse && !abnormal.IsForceHit(eActionType.SILENCE, 2), "Expired force-hit still enabled.");

		foreach (var source in new[] { Enhancement.KNIGHT_ENHANCE, Enhancement.ROLE, Enhancement.LABYRINTH, Enhancement.RELIC })
		{
			var parameter = new UnitComponentParameter(null) { StartPhysicalPenetrate = 150, StartMagicPenetrate = 250 };
			void Apply(eParamType type) => parameter.ApplyEnhanceValue(type, 100, false, false, source);
			Apply(eParamType.PHYSICAL_PENETRATE);
			Apply(eParamType.MAGIC_PENETRATE);
			bool direct = source is Enhancement.LABYRINTH or Enhancement.RELIC;
			check(parameter.PhysicalPenetrate == (direct ? 100 : 2) && parameter.MagicPenetrate == (direct ? 100 : 3), "Wrong penetration units for " + source);
			Apply(eParamType.PHYSICAL_CRITICAL_DAMAGE_RATE);
			Apply(eParamType.MAGIC_CRITICAL_DAMAGE_RATE);
			Apply(eParamType.PHYSICAL_DAMAGE_UP_PERCENT);
			Apply(eParamType.MAGIC_DAMAGE_UP_PERCENT);
			bool permyriad = source is Enhancement.ROLE or Enhancement.RELIC;
			check(parameter.PhysicalCriticalDamagePermyriad == (permyriad ? 100 : 0) && parameter.MagicCriticalDamagePermyriad == (permyriad ? 100 : 0) &&
				parameter.PhysicalCriticalDamageRate == (permyriad ? 0 : 100) && parameter.MagicCriticalDamageRate == (permyriad ? 0 : 100), "Wrong critical damage units for " + source);
			check(parameter.AdditionalPhysicalDamageUpPermyriad == (permyriad ? 100 : 0) && parameter.AdditionalMagicDamageUpPermyriad == (permyriad ? 100 : 0) &&
				parameter.AdditionalPhysicalDamageUpPercent == (permyriad ? 0 : 100) && parameter.AdditionalMagicDamageUpPercent == (permyriad ? 0 : 100), "Wrong damage units for " + source);
		}
		var values = new UnitComponentParameter(null);
		Reject(() => values.ApplyEnhanceValue(eParamType.ATK, 1, false, false, Enhancement.CONNECT_LEVEL), "CONNECT_LEVEL");
		Reject(() => values.ApplyEnhanceValue(eParamType.ATK, 1, false, false, Enhancement.PARTY), "PARTY");
		check(values.TranscendDamageParameterContainer.CalcTranscendDamage(10, 30) == 0, "Empty party bonus changed damage.");
		Reject(() => values.ApplyTranscendDamageParameter(new Elements.Data.TranscendDamageParameter(1, 2)), "Connect Rank");
		check(SkillDefine.CalcEvolutionSkillType(1010112) == SkillDefine.eSkillEvolutionType.EVOLUTION &&
			SkillDefine.CalcEvolutionSkillType(1010122) == SkillDefine.eSkillEvolutionType.REVOLUTION &&
			SkillDefine.CalcEvolutionSkillType(1010132) == SkillDefine.eSkillEvolutionType.NORMAL, "Skill evolution digit was decoded incorrectly.");
		var unit = new UnitData();
		unit.SetUnitRarity(5); unit.SetBattleRarity(4);
		check(unit.GetCurrentRarity() == 4, "Five-star unit ignored the battle rarity.");
		unit.SetUnitRarity(6);
		check(unit.GetCurrentRarity() == 6, "Six-star unit incorrectly used the battle rarity.");
	}
}
