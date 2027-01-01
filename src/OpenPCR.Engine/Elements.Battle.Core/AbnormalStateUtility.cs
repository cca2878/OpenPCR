namespace Elements.Battle.Core
{
	public static class AbnormalStateUtility
	{
		[global::OpenPCR.Migration("657ec8c1-4ad4-4aa0-9d24-6eaa88afb365")]
		public static eAbnormalStateCategory GetAbnormalStateCategory(eAbnormalState abnormalState)
		{
			switch (abnormalState)
			{
				case eAbnormalState.GUARD_ATK:
					return eAbnormalStateCategory.DAMAGE_RESISTANCE_ATK;
				case eAbnormalState.GUARD_MGC:
					return eAbnormalStateCategory.DAMAGE_RESISTANCE_MGK;
				case eAbnormalState.DRAIN_ATK:
					return eAbnormalStateCategory.DAMAGE_RESISTANCE_ATK;
				case eAbnormalState.DRAIN_MGC:
					return eAbnormalStateCategory.DAMAGE_RESISTANCE_MGK;
				case eAbnormalState.GUARD_BOTH:
				case eAbnormalState.DRAIN_BOTH:
					return eAbnormalStateCategory.DAMAGE_RESISTANCE_BOTH;
				case eAbnormalState.HASTE:
					return eAbnormalStateCategory.SPEED;
				case eAbnormalState.POISON:
					return eAbnormalStateCategory.POISON;
				case eAbnormalState.BURN:
					return eAbnormalStateCategory.BURN;
				case eAbnormalState.CURSE:
					return eAbnormalStateCategory.CURSE;
				case eAbnormalState.SLOW:
					return eAbnormalStateCategory.SPEED;
				case eAbnormalState.PARALYSIS:
					return eAbnormalStateCategory.PARALYSIS;
				case eAbnormalState.FREEZE:
					return eAbnormalStateCategory.FREEZE;
				case eAbnormalState.CONVERT:
					return eAbnormalStateCategory.CONVERT;
				case eAbnormalState.PHYSICS_DARK:
					return eAbnormalStateCategory.PHYSICAL_DARK;
				case eAbnormalState.SILENCE:
					return eAbnormalStateCategory.SILENCE;
				case eAbnormalState.CHAINED:
					return eAbnormalStateCategory.CHAINED;
				case eAbnormalState.SLEEP:
					return eAbnormalStateCategory.SLEEP;
				case eAbnormalState.STUN:
					return eAbnormalStateCategory.STUN;
				case eAbnormalState.DETAIN:
					return eAbnormalStateCategory.DETAIN;
				case eAbnormalState.NO_EFFECT_SLIP_DAMAGE:
					return eAbnormalStateCategory.NO_EFFECT_SLIP_DAMAGE;
				case eAbnormalState.NO_DAMAGE_MOTION:
					return eAbnormalStateCategory.NO_DAMAGE;
				case eAbnormalState.NO_ABNORMAL:
					return eAbnormalStateCategory.NO_ABNORMAL;
				case eAbnormalState.NO_DEBUF:
					return eAbnormalStateCategory.NO_DEBUF;
				case eAbnormalState.ACCUMULATIVE_DAMAGE:
					return eAbnormalStateCategory.ACCUMULATIVE_DAMAGE;
				case eAbnormalState.DECOY:
					return eAbnormalStateCategory.DECOY;
				case eAbnormalState.MIFUYU:
					return eAbnormalStateCategory.MIFUYU;
				case eAbnormalState.STONE:
					return eAbnormalStateCategory.STONE;
				case eAbnormalState.REGENERATION:
					return eAbnormalStateCategory.REGENERATION;
				case eAbnormalState.PHYSICS_DODGE:
					return eAbnormalStateCategory.PHYSICS_DODGE;
				case eAbnormalState.CONFUSION:
					return eAbnormalStateCategory.CONFUSION;
				case eAbnormalState.VENOM:
					return eAbnormalStateCategory.VENOM;
				case eAbnormalState.COUNT_BLIND:
					return eAbnormalStateCategory.COUNT_BLIND;
				case eAbnormalState.INHIBIT_HEAL:
					return eAbnormalStateCategory.INHIBIT_HEAL;
				case eAbnormalState.FEAR:
					return eAbnormalStateCategory.FEAR;
				case eAbnormalState.TP_REGENERATION:
					return eAbnormalStateCategory.TP_REGENERATION;
				case eAbnormalState.HEX:
					return eAbnormalStateCategory.HEX;
				case eAbnormalState.FAINT:
					return eAbnormalStateCategory.FAINT;
				case eAbnormalState.PARTS_NO_DAMAGE:
					return eAbnormalStateCategory.PARTS_NO_DAMAGE;
				case eAbnormalState.COMPENSATION:
					return eAbnormalStateCategory.COMPENSATION;
				case eAbnormalState.CUT_ATK_DAMAGE:
					return eAbnormalStateCategory.CUT_ATK_DAMAGE;
				case eAbnormalState.CUT_MGC_DAMAGE:
					return eAbnormalStateCategory.CUT_MGC_DAMAGE;
				case eAbnormalState.CUT_ALL_DAMAGE:
					return eAbnormalStateCategory.CUT_ALL_DAMAGE;
				case eAbnormalState.LOG_ATK_BARRIER:
					return eAbnormalStateCategory.LOG_ATK_BARRIR;
				case eAbnormalState.LOG_MGC_BARRIER:
					return eAbnormalStateCategory.LOG_MGC_BARRIR;
				case eAbnormalState.LOG_ALL_BARRIER:
					return eAbnormalStateCategory.LOG_ALL_BARRIR;
				case eAbnormalState.PAUSE_ACTION:
					return eAbnormalStateCategory.PAUSE_ACTION;
				case eAbnormalState.UB_SILENCE:
					return eAbnormalStateCategory.UB_SILENCE;
				case eAbnormalState.MAGIC_DARK:
					return eAbnormalStateCategory.MAGIC_DARK;
				case eAbnormalState.HEAL_DOWN:
					return eAbnormalStateCategory.HEAL_DOWN;
				case eAbnormalState.NPC_STUN:
					return eAbnormalStateCategory.NPC_STUN;
				case eAbnormalState.DECREASE_HEAL:
					return eAbnormalStateCategory.DECREASE_HEAL;
				case eAbnormalState.POISON_BY_BEHAVIOUR:
					return eAbnormalStateCategory.POISON_BY_BEHAVIOUR;
				case eAbnormalState.CRYSTALIZE:
					return eAbnormalStateCategory.CRYSTALIZE;
				case eAbnormalState.DAMAGE_LIMIT_ATK:
					return eAbnormalStateCategory.DAMAGE_LIMIT_ATK;
				case eAbnormalState.DAMAGE_LIMIT_MGC:
					return eAbnormalStateCategory.DAMAGE_LIMIT_MGC;
				case eAbnormalState.DAMAGE_LIMIT_ALL:
					return eAbnormalStateCategory.DAMAGE_LIMIT_ALL;
				case eAbnormalState.STUN2:
					return eAbnormalStateCategory.STUN2;
				case eAbnormalState.POISON2:
					return eAbnormalStateCategory.POISON2;
				case eAbnormalState.CURSE2:
					return eAbnormalStateCategory.CURSE2;
				case eAbnormalState.CONFUSION2:
					return eAbnormalStateCategory.CONFUSION2;
				case eAbnormalState.NO_DAMAGE_MOTION2:
					return eAbnormalStateCategory.NO_DAMAGE2;
				case eAbnormalState.REGENERATION2:
					return eAbnormalStateCategory.REGENERATION2;
				case eAbnormalState.TP_REGENERATION2:
					return eAbnormalStateCategory.TP_REGENERATION2;
				case eAbnormalState.SLOW_OVERLAP:
				case eAbnormalState.HASTE_OVERLAP:
					return eAbnormalStateCategory.SPEED_OVERLAP;
				case eAbnormalState.SPY:
					return eAbnormalStateCategory.SPY;
				case eAbnormalState.ENERGY_DAMAGE_REDUCE:
					return eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE;
				case eAbnormalState.BLACK_FRAME:
					return eAbnormalStateCategory.BLACK_FRAME;
				case eAbnormalState.FLIGHT:
					return eAbnormalStateCategory.FLIGHT;
				case eAbnormalState.ACCUMULATIVE_DAMAGE_FOR_ALL_ENEMY:
					return eAbnormalStateCategory.ACCUMULATIVE_DAMAGE_FOR_ALL_ENEMY;
				case eAbnormalState.WORLD_LIGHTNING:
					return eAbnormalStateCategory.WORLD_LIGHTNING;
				case eAbnormalState.MAGIC_DODGE:
					return eAbnormalStateCategory.MAGIC_DODGE;
				case eAbnormalState.TAUNT:
					return eAbnormalStateCategory.TAUNT;
				case eAbnormalState.HP_LOWER_LIMIT:
					return eAbnormalStateCategory.HP_LOWER_LIMIT;
				case eAbnormalState.CHAINED_ACN:
					return eAbnormalStateCategory.CHAINED_ACN;
				case eAbnormalState.PUPPET:
					return eAbnormalStateCategory.PUPPET;
				case eAbnormalState.DISABLE_HEAL:
					return eAbnormalStateCategory.DISABLE_HEAL;
				case eAbnormalState.RATIO_SLIP:
					return eAbnormalStateCategory.RATIO_SLIP;
				case eAbnormalState.BERSERK:
					return eAbnormalStateCategory.BERSERK;
				case eAbnormalState.ALL_FEAR:
					return eAbnormalStateCategory.ALL_FEAR;
				case eAbnormalState.REDUCTION_ATK_DAMAGE:
					return eAbnormalStateCategory.REDUCTION_ATK_DAMAGE;
				case eAbnormalState.REDUCTION_MGC_DAMAGE:
					return eAbnormalStateCategory.REDUCTION_MGC_DAMAGE;
				case eAbnormalState.REDUCTION_ALL_DAMAGE:
					return eAbnormalStateCategory.REDUCTION_ALL_DAMAGE;
				case eAbnormalState.STACKABLE_SLIP:
					return eAbnormalStateCategory.STACKABLE_SLIP;
				case eAbnormalState.ENERGY_DAMAGE_REDUCE_LIMIT:
					return eAbnormalStateCategory.ENERGY_DAMAGE_REDUCE_LIMIT;
				default:
					return eAbnormalStateCategory.NONE;
			}
		}

		[global::OpenPCR.Migration("e7f2afa7-c039-4385-82d2-33a79cae155d")]
		public static eAbnormalState GetAbnormalState(eOverwriteAbnormalState _abnormalState)
		{
			return unchecked((global::Elements.Battle.Core.eAbnormalState)(((unchecked((uint)(@_abnormalState)) == 1u) ? 11u : ((unchecked((uint)(@_abnormalState)) == 2u) ? 7u : 0u))));
		}

		[global::OpenPCR.Migration("e3a9f32a-7c9e-484b-a0db-335cded9a568")]
		public static bool IsUnableAbnormalState(eAbnormalState _state)
		{
			switch (_state)
			{
				case eAbnormalState.PARALYSIS:
				case eAbnormalState.FREEZE:
				case eAbnormalState.CHAINED:
				case eAbnormalState.SLEEP:
				case eAbnormalState.STUN:
				case eAbnormalState.DETAIN:
				case eAbnormalState.STONE:
				case eAbnormalState.FAINT:
				case eAbnormalState.PAUSE_ACTION:
				case eAbnormalState.NPC_STUN:
				case eAbnormalState.CRYSTALIZE:
				case eAbnormalState.STUN2:
				case eAbnormalState.CHAINED_ACN:
					return true;
				default:
					return false;
			}
		}

		[global::OpenPCR.Migration("fb15db65-b374-48e0-8553-40205a8febd0")]
		public static bool CanOverlapAbnormalState(eAbnormalState _abnormalState)
		{
			if ((unchecked((uint)(@_abnormalState)) == 7u))
			{
				return true;
			}
			else
			{
				if ((unchecked((uint)(@_abnormalState)) == 11u))
				{
					return true;
				}
				else
				{
					return (((unchecked(unchecked((uint)(@_abnormalState)) - 65u) < 2u) ? 1u : 0u) != 0);
				}
			}
		}
	}
}
