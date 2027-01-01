using System;
using global::OpenPCR.Foundation;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Elements.Battle.Core
{
	public class AutoRevivalData
	{
		public enum eValueElementType
		{
			PHYSICS = 1,
			MAGIC
		}

		public enum eValueType
		{
			NORMAL = 1,
			PERCENT
		}

		private const int ENCHANT_UNBEATABLE_VALUE = 99;
		private const int NO_DISP_NUM = 1;
		private BasePartsData partsData;
		private eValueElementType valueElementType = eValueElementType.PHYSICS;
		private double value;
		private double parameterRate;
		private int counter;
		private double timer;
		private eStateIconType iconType;
		private eValueType valueType = eValueType.NORMAL;
		private eEffectType effectType;
		private IBattleManagerForActionParameter battleManager;
		[global::OpenPCR.Migration("a68d2d40-f55b-40ba-887f-c0a67c7a576d")]
		public AutoRevivalData(BasePartsData _partsData, int _detail1, int _detail3, Dictionary<eValueNumber, double> _valueDictionary, UnitCtrl _owner, eStateIconType _iconType, eEffectType _effectType, Skill _skill, IBattleManagerForActionParameter _battleManager)
		{
			partsData = _partsData;
			owner = _owner;
			valueElementType = (eValueElementType)_detail1;
			valueType = (eValueType)global::OpenPCR.NativeNumeric.ToInt32(_valueDictionary[eValueNumber.VALUE_1]);
			value = _valueDictionary[eValueNumber.VALUE_2];
			parameterRate = _valueDictionary[eValueNumber.VALUE_4];
			counter = global::OpenPCR.NativeNumeric.ToInt32(_valueDictionary[eValueNumber.VALUE_6]);
			timer = _valueDictionary[eValueNumber.VALUE_5];
			iconType = _iconType;
			effectType = _effectType;
			isEnchantUnbeatable = _detail3 == ENCHANT_UNBEATABLE_VALUE;
			if (_iconType != eStateIconType.NONE)
			{
				_owner.ComponentAbnormal.OnChangeState.Call(_iconType, true);
				if (counter != NO_DISP_NUM)
					_owner.ComponentAbnormal.OnChangeStateNum(iconType, counter);
			}

			_owner.AppendCoroutine(updateTimer(_owner), ePauseType.SYSTEM, null);
			skill = _skill;
			battleManager = _battleManager;
		}

		[global::OpenPCR.Migration("229e5e1e-d914-4327-b18e-6ef1c21e85cc")]
		private IEnumerator updateTimer(UnitCtrl _target)
		{
			while (!(timer <= 0.0) && counter > 0 && !_target.ComponentState.IdleOnly && !_target.ComponentState.IsDead)
			{
				timer -= (double)_target.DeltaTimeForPause;
				yield return null;
			}

			if (counter > 0)
				_target.ComponentAbnormal.OnChangeState(iconType, false);
			counter = 0;
			timer = 0.0;
		}

		[global::OpenPCR.Migration("ffa73c9e-600c-4c10-92b8-45f77c180011")]
		public bool TryExec()
		{
			if (counter == 0 || timer <= 0.0)
				return false;
			counter = unchecked(counter - 1);
			owner.ComponentAbnormal.IsAutoRevivalSkillExecuting = true;
			owner.ComponentState.StopWalkForAutoRevival();
			if (counter == 0)
				owner.ComponentAbnormal.OnChangeState(iconType, false);
			else
				owner.ComponentAbnormal.OnChangeStateNum(iconType, counter);
			cureUnableAbnormalState();
			applyHeal();
			if (isEnchantUnbeatable)
				owner.ComponentAbnormal.IsUnbeatableForAutoRevival = true;
			execSkill();
			return true;
		}

		[global::OpenPCR.Migration("d355a60a-86d2-49a0-85a0-3d35678a0e0c")]
		private void cureUnableAbnormalState()
		{
			foreach (eAbnormalState state in Enum.GetValues(typeof(eAbnormalState)))
			{
				if (state == eAbnormalState.NONE)
					continue;
				if (owner.ComponentAbnormal.IsAbnormalState(state) && judgeReleaseTargetState(state))
					owner.ComponentAbnormal.EnableAbnormalState(state, false, false, false, true);
			}

			if (owner.ComponentAbnormal.ToadDatas.Count > 0)
				owner.ComponentAbnormal.ToadDatas[0].Enable = false;
		}

		[global::OpenPCR.Migration("d864fbf2-5699-41f0-960b-6bc3c28713ea")]
		private bool judgeReleaseTargetState(eAbnormalState _state)
		{
			if (!AbnormalStateUtility.IsUnableAbnormalState(_state))
				return _state == eAbnormalState.SILENCE || _state == eAbnormalState.BERSERK;
			return owner.ComponentAbnormal.AbnormalStateCategoryDataDictionary[AbnormalStateUtility.GetAbnormalStateCategory(_state)].ActionType != eActionType.FORCE_CHANGE_SPEED;
		}

		[global::OpenPCR.Migration("08da0ea8-d480-4901-9db9-54ec0a8047a7")]
		private void applyHeal()
		{
			UnitCtrl unit = owner;
			eValueType type = valueType;
			eValueElementType element = valueElementType;
			long result;
			if (type == eValueType.PERCENT)
			{
				result = BattleUtil.DoubleToLong(value * (double)(long)unit.ComponentParameter.MaxHp / 100.0);
			}
			else if (type == eValueType.NORMAL)
			{
				UnitComponentParameterClamped clamped = unit.ComponentParameterClamped;
				long stat;
				if (unit.IsPartsBoss)
					stat = element == eValueElementType.PHYSICS ? partsData.GetAtkZero() : partsData.GetMagicStrZero();
				else
					stat = element == eValueElementType.PHYSICS ? (long)clamped.AtkZero : (long)clamped.MagicStrZero;
				result = BattleUtil.DoubleToLong(value + parameterRate * (double)stat);
			}
			else
				result = 0;
			UnitCtrl target = owner;
			UnitComponentDamageControl damageControl = target.ComponentDamageControl;
			double healDown = target.ComponentAbnormal.GetHealDownValue();
			damageControl.SetRecovery(result, 0, (eInhibitHealType)(element != eValueElementType.PHYSICS ? 1 : 0), target, false, null, healDown, effectType == eEffectType.COMMON, true, false, false, true, null, true);
		}

		[global::OpenPCR.Migration("f38dc69e-8a47-48bc-9623-bf9426995508")]
		private void execSkill()
		{
			if (battleManager.ChargeSkillTurn != eChargeSkillTurn.NONE)
				owner.AppendCoroutine(waitChargeSkillTurnNone(), ePauseType.SYSTEM, owner);
			else
				trySkill();
		}

		[global::OpenPCR.Migration("543c2ec6-234c-4528-b7bd-ede895fa4838")]
		private void trySkill()
		{
			global::Elements.UnitCtrl nativeValue1 = (this).owner;
			if (global::System.Object.ReferenceEquals(nativeValue1, null))
				throw new global::System.NullReferenceException();
			global::Elements.Battle.Core.UnitComponentAbnormal nativeValue2 = (nativeValue1).ComponentAbnormal;
			if (global::System.Object.ReferenceEquals(nativeValue2, null))
				throw new global::System.NullReferenceException();
			int nativeValue3 = (nativeValue2).KnockBackEnableCount;
			if ((unchecked((int)(unchecked((uint)(nativeValue3)))) < unchecked((int)(1u))))
			{
				(this).execSkillImpl();
				return;
			}
			else
			{
				global::System.Collections.IEnumerator nativeResult2 = (this).waitKnockBackEnd();
				global::Elements.UnitCtrl nativeValue4 = (this).owner;
				(nativeValue1).AppendCoroutine((global::System.Collections.IEnumerator)(nativeResult2), unchecked((global::Elements.ePauseType)(1u)), (global::Elements.UnitCtrl)(nativeValue4));
				return;
			}
		}

		[global::OpenPCR.Migration("1b3ddfe8-7a7e-4005-9313-15818d4d245b")]
		private void execSkillImpl()
		{
			if (owner.ComponentState.IsDead || owner.ComponentAbnormal.IsUnableActionState())
			{
				releaseAutoRevivalFlags();
				return;
			}

			var state = owner.ComponentState;
			state.CancelByAwake = true;
			state.CurrentTriggerSkillId = skill.SkillId;
			if (state.CurrentState == ActionState.DAMAGE)
				state.StopUpdateDamage();
			owner.ComponentState.SetState(ActionState.SKILL, 0, skill.SkillId, false);
			owner.AppendCoroutine(waitAutoRevivalSkillEndAndReleaseExecuting(), ePauseType.SYSTEM, owner);
			if (isEnchantUnbeatable)
				owner.AppendCoroutine(waitSkillEndAndReleaseUnbeatable(), ePauseType.SYSTEM, owner);
		}

		[global::OpenPCR.Migration("99265219-3b17-46a1-ac6e-db79c189723f")]
		private IEnumerator waitChargeSkillTurnNone()
		{
			do
			{
				yield return null;
				if (owner.ComponentState.IsDead || owner.ComponentState.IdleOnly)
				{
					releaseAutoRevivalFlags();
					yield break;
				}
			}
			while (battleManager.ChargeSkillTurn != eChargeSkillTurn.NONE);
			trySkill();
		}

		[global::OpenPCR.Migration("2e417155-81b7-4422-b1d1-a739fb466f4b")]
		private IEnumerator waitKnockBackEnd()
		{
			while (owner.ComponentAbnormal.KnockBackEnableCount > 0)
			{
				if (owner.ComponentState.IsDead || owner.ComponentState.IdleOnly)
				{
					releaseAutoRevivalFlags();
					yield break;
				}
				yield return null;
			}
			if (owner.ComponentState.IsDead)
				releaseAutoRevivalFlags();
			else
				execSkillImpl();
		}

		[global::OpenPCR.Migration("962b8b59-141d-4b30-bda3-cee2f7a76b7b")]
		private IEnumerator waitAutoRevivalSkillEndAndReleaseExecuting()
		{
			float waitTime = getMaxExecTime();
			float time = 0f;
			while (!(time > waitTime) && !owner.ComponentState.IdleOnly && !owner.ComponentState.IsDead)
			{
				time += battleManager.DeltaTime;
				yield return null;
			}

			yield return null;
			releaseAutoRevivalSkillExecuting();
		}

		[global::OpenPCR.Migration("fbafda3c-bde0-4fb9-b52e-826010f31133")]
		private IEnumerator waitSkillEndAndReleaseUnbeatable()
		{
			while (owner.ComponentState.CurrentState == ActionState.SKILL && !owner.ComponentState.IdleOnly && !owner.ComponentState.IsDead)
				yield return null;
			releaseUnbeatableForAutoRevival();
		}

		[global::OpenPCR.Migration("7db635b0-a3f7-475e-8ee4-067b17118971")]
		private float getMaxExecTime()
		{
			float maximum = 0f;
			for (int i = 0, count = skill.ActionParameters.Count; i < count; i++)
			{
				ActionParameter action = skill.ActionParameters[i];
				if (action.ActionType == eActionType.AUTO_REVIVAL || action.ExecTime == null)
					continue;
				for (int j = 0, length = action.ExecTime.Length; j < length; j++)
					maximum = Math.Max(maximum, action.ExecTime[j]);
			}
			return maximum;
		}

		[global::OpenPCR.Migration("b32e3c0e-5855-4311-a4a5-85e6f24323e9")]
		private void releaseAutoRevivalSkillExecuting()
		{
			owner.ComponentAbnormal.IsAutoRevivalSkillExecuting = false;
		}

		[global::OpenPCR.Migration("eb4da872-0367-4917-b4df-bd82de5e4b46")]
		private void releaseUnbeatableForAutoRevival()
		{
			owner.ComponentAbnormal.IsUnbeatableForAutoRevival = false;
			battleManager.UpdateAbnormalStateField();
		}

		[global::OpenPCR.Migration("f26aa48d-e86f-4124-9e4c-257f5adc0be6")]
		private void releaseAutoRevivalFlags()
		{
			releaseAutoRevivalSkillExecuting();
			releaseUnbeatableForAutoRevival();
		}

		private global::Elements.UnitCtrl owner;
		private global::Elements.Skill skill;
		private bool isEnchantUnbeatable;
	}
}
