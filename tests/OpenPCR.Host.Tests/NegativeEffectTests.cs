using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Battle.Core;
using Random = OpenPCR.Runtime.Api.Random;
using OpenPCR;

internal static class NegativeEffectTests
{
	private static T Blank<T>() where T : class => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

	internal static void Run(Action<bool, string> check)
	{
		var target = Blank<UnitCtrl>();
		var abnormal = new UnitComponentAbnormal(target, null, null);
		RuntimeBinding.Set(target, "ComponentAbnormal", abnormal);
		var flags = (Dictionary<eAbnormalState, bool>)RuntimeBinding.Get(abnormal, "abnormalStateFlagDictionary")!;
		var counters = (Dictionary<BuffParamKind, int>)RuntimeBinding.Get(abnormal, "debuffCounterDictionary")!;
		var overlap = (Dictionary<eAbnormalState, List<int>>)RuntimeBinding.Get(abnormal, "overlapAbnormalStateIndexList")!;
		check(abnormal.GetNegativeEffectCount() == 0 && abnormal.GetDebuffDamageUpValue() == 1.0, "An empty unit has a negative effect.");
		check(AbnormalStateDefine.ABNORMAL_CONST_DATA.Count == 87 && AbnormalStateDefine.IS_EFFECT_BOSS_BODY_ONLY.Count == 22 &&
			UnitComponentAbnormal.BUFF_DEBUFF_ICON_DIC[BuffParamKind.DEBUFF_ENHANCE].BuffIcon == eStateIconType.DEBUFF_ENHANCE,
			"Missing status or buff metadata.");
		flags[eAbnormalState.HASTE] = true;
		flags[eAbnormalState.POISON] = true;
		flags[eAbnormalState.SLOW] = true;
		overlap[eAbnormalState.HASTE_OVERLAP].Add(1);
		overlap[eAbnormalState.SLOW_OVERLAP].AddRange([2, 3]);
		abnormal.IncrementDebuffCount(BuffParamKind.PHYSICAL_DAMAGE_UP_PERCENT);
		abnormal.IncrementDebuffCount(BuffParamKind.PHYSICAL_DAMAGE_UP_PERCENT);
		abnormal.IncrementDebuffCount(BuffParamKind.MAGIC_DAMAGE_UP_PERCENT);
		check(abnormal.GetNegativeEffectCount() == 5, "Only one count per debuff kind or slow overlap list.");
		var ratios = (List<DebuffDamageUpData>)RuntimeBinding.Get(abnormal, "debuffDamageUpDataList")!;
		ratios.Add(new() { DebuffDamageUpValue = 0.25, DebuffDamageUpLimitValue = 2, EffectType = DebuffDamageUpData.eEffectType.ADD });
		ratios.Add(new() { DebuffDamageUpValue = 0.125, DebuffDamageUpLimitValue = 0.5, EffectType = DebuffDamageUpData.eEffectType.SUBTRACT });
		check(abnormal.GetDebuffDamageUpValue() == 1 && abnormal.GetNegativeEffectCount() == 5, "Positive and negative limits changed the effect count.");
		abnormal.DecrementDebuffCount(BuffParamKind.PHYSICAL_DAMAGE_UP_PERCENT);
		check(abnormal.GetNegativeEffectCount() == 5, "A second stack still exists.");
		abnormal.DecrementDebuffCount(BuffParamKind.PHYSICAL_DAMAGE_UP_PERCENT);
		flags[eAbnormalState.SLOW] = false;
		check(abnormal.GetDebuffDamageUpValue() == 1.75 * 0.625, "Wrong multiplier for three negative effects.");

		var give = Blank<GiveValueAction>();
		var source = Blank<UnitCtrl>();
		var skill = new Skill();
		var parameters = new Dictionary<eValueNumber, double> { [eValueNumber.VALUE_1] = 17, [eValueNumber.VALUE_2] = 1.5 };
		var output = new Dictionary<eValueNumber, double>();
		RuntimeBinding.Call(give, "createValue", source, skill, parameters, output, eValueNumber.VALUE_4, new BasePartsData { Owner = target });
		check(output[eValueNumber.VALUE_4] == 4.5, "GiveValue type 17 must multiply the target's count.");

		// Exercise lookup coverage independently of the external action guards.
		foreach (var flag in flags.Keys) flags[flag] = true;
		foreach (var kind in counters.Keys) counters[kind] = 1;
		abnormal.ToadDatas.Add(Blank<ToadData>());
		abnormal.UbAbnormalDataList.Add(Blank<UbAbnormalData>());
		((List<AweAction.AweData>)RuntimeBinding.Get(abnormal, "aweDatas")!).Add(Blank<AweAction.AweData>());
		check(abnormal.GetNegativeEffectCount() == 70, "The count needs 44 state checks, four lists and 22 distinct parameters.");

		give.Value = new() { [eValueNumber.VALUE_1] = 2, [eValueNumber.VALUE_6] = 0 };
		give.ActionId = 1;
		give.ExecTime = [0f];
		skill.ActionParameters = [give];
		give.ExecActionOnStart(skill, source, null);
		give.ExecActionOnStart(skill, source, null);
		give.OnDefeatEnemy();
		check(skill.IsDefeatNumberCountSubscribed && skill.DefeatEnemyCount == 1, "Reusing a skill registered the same defeat callback twice.");

		CheckSealRemoval(check, target, abnormal, skill);
		CheckCharmAndResist(check);
		CheckSpyAndExtensions(check);

		var action = Blank<ActionParameter>();
		action.Initialize();
		var trigger = Blank<TriggerAction>();
		action.AllSealDamageCutExecValueDic = new();
		action.AlreadyTriggeredActions = [trigger];
		action.AlreadyTriggeredTargetDictionary = new() { [trigger] = [target] };
		action.ReductionDamageAtkDictionary = new();
		action.ReductionDamageMgcDictionary = new();
		action.ReductionDamageAllDictionary = new();
		action.ReductionDamageAtkDictionaryForEnergy = new();
		action.ReductionDamageMgcDictionaryForEnergy = new();
		action.ReductionDamageAllDictionaryForEnergy = new();
		action.ExecedMultiBossList = [];
		action.ReadyAction(source, null, skill);
		check(action.AlreadyTriggeredActions.Count == 0 && action.AlreadyTriggeredTargetDictionary.Count == 0,
			"ReadyAction left a previous trigger or its targets enabled.");
	}

	private static void CheckSpyAndExtensions(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		RuntimeBinding.Set(manager, "fieldDataDictionary", new Dictionary<int, List<FieldDataBase>>());
		UnitCtrl Unit()
		{
			var unit = Blank<UnitCtrl>();
			RuntimeBinding.Set(unit, "ComponentAbnormal", new UnitComponentAbnormal(unit, manager, null));
			RuntimeBinding.Set(unit, "ComponentState", Blank<UnitComponentState>());
			RuntimeBinding.Set(unit, "ComponentParameter", new UnitComponentParameter(null) { Hp = 1 });
			return unit;
		}
		var spy = Unit();
		var ally = Unit();
		spy.ComponentAbnormal.EnableAbnormalState(eAbnormalState.SPY, true);
		var timer = (IEnumerator)RuntimeBinding.Call(Blank<SpyAction>(), "updateSpy", spy, new List<UnitCtrl> { spy, ally })!;
		check(timer.MoveNext() && timer.MoveNext() && spy.ComponentAbnormal.IsAbnormalState(eAbnormalState.SPY),
			"A visible ally should keep the spy active after the first yield.");
		ally.ComponentAbnormal.EtherealizationMagicCount = 1;
		check(!timer.MoveNext() && !spy.ComponentAbnormal.IsAbnormalState(eAbnormalState.SPY),
			"An ethereal ally should allow the spy effect to expire.");

		var duration = Blank<AddAbnormalEffectTimeAction>();
		var values = new Dictionary<eValueNumber, double>
		{
			[eValueNumber.VALUE_4] = 0,
			[eValueNumber.VALUE_5] = -1,
			[eValueNumber.VALUE_6] = 1,
			[eValueNumber.VALUE_7] = -1
		};
		List<eAbnormalState> ListTargets() => (List<eAbnormalState>)RuntimeBinding.Call(duration, "createTargetStateList", values)!;
		duration.ActionDetail1 = 13;
		check(ListTargets() is [eAbnormalState.SILENCE, eAbnormalState.UB_SILENCE], "Duration targets lost their order.");
		foreach (var (detail, subtype) in new[] { (13, 2), (9, (int)eSlipDamageType.STACKABLE_SLIP) })
		{
			duration.ActionDetail1 = detail;
			values[eValueNumber.VALUE_7] = subtype;
			try
			{
				ListTargets();
				check(false, $"Unsupported duration target {detail}/{subtype} was accepted.");
			}
			catch (OutOfBoundaryException error)
			{
				check(error.Member.Contains(detail == 13 ? "BERSERK" : "STACKABLE_SLIP"), error.Message);
			}
		}
	}

	private static void CheckSealRemoval(Action<bool, string> check, UnitCtrl target, UnitComponentAbnormal abnormal, Skill skill)
	{
		var action = Blank<SealAction>();
		action.ActionDetail1 = 1;
		action.SkipAppendIsAlreadyExeced = true;
		action.ActionSubEffectList = [];
		var part = new BasePartsData { Owner = target };
		var values = new Dictionary<eValueNumber, double>
		{
			[eValueNumber.VALUE_1] = 3,
			[eValueNumber.VALUE_2] = (int)eStateIconType.NONE,
			[eValueNumber.VALUE_4] = 0,
			[eValueNumber.VALUE_5] = 1
		};
		void Execute() => action.ExecAction(target, part, 0, null, skill, 0f, null, values);
		Execute();
		var seal = abnormal.SealDictionary[eStateIconType.NONE];
		check(!seal.NotifyStateIcon && seal.DisplayCount, "No icon should be displayed for NONE, even if display count is requested.");
		var trace = new List<string>();
		abnormal.OnChangeState = (_, enabled) => trace.Add("icon:" + enabled);
		abnormal.OnChangeStateNum = (_, count) => trace.Add("count:" + count);
		seal.OnRemoveAction = (id, last) => trace.Add($"remove:{id}:{last}");
		IEnumerator Prime(int id)
		{
			seal.Count = 1;
			RuntimeBinding.Set(seal, "enableSealIdList", new List<int> { id });
			var timer = (IEnumerator)RuntimeBinding.Call(seal, "updateData", 0f, target, eStateIconType.NONE, id)!;
			((Dictionary<int, IEnumerator>)RuntimeBinding.Get(seal, "updateDataDic")!).Add(id, timer);
			return timer;
		}

		values[eValueNumber.VALUE_4] = -1;
		Prime(4);
		Execute();
		check(seal.Count == 0 && trace is ["remove:4:True"], "A passive seal must expire immediately without icon callbacks.");
		trace.Clear();
		seal.NotifyStateIcon = true;
		var deferred = Prime(7);
		values[eValueNumber.VALUE_5] = 0;
		Execute();
		check(seal.Count == 1 && trace.Count == 0, "Removing a non-passive seal must wait for the timer.");
		check(!deferred.MoveNext() && trace is ["remove:7:True", "count:0", "icon:False"], "Wrong expiry callbacks for a visible seal.");
	}

	private static void CheckCharmAndResist(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		RuntimeBinding.Set(manager, "GameState", eBattleGameState.IDLE);
		var owner = Blank<UnitCtrl>();
		var abnormal = new UnitComponentAbnormal(owner, manager, null);
		var state = Blank<UnitComponentState>();
		var parameter = new UnitComponentParameter(null);
		var clamped = new UnitComponentParameterClamped(100, false);
		RuntimeBinding.Set(clamped, "componentParameter", parameter);
		RuntimeBinding.Set(owner, "ComponentParameter", parameter);
		RuntimeBinding.Set(owner, "ComponentParameterClamped", clamped);
		RuntimeBinding.Set(owner, "ComponentState", state);
		RuntimeBinding.Set(owner, "ComponentAbnormal", abnormal);
		var target = new BasePartsData { Owner = owner };
		var charm = Blank<CharmAction>();
		var skill = new Skill();
		charm.Value = new() { [eValueNumber.VALUE_6] = 1 };
		charm.ExecActionOnStart(skill, owner, null);
		check(charm.IgnoreProtect, "An immunity-bypassing charm failed to bypass protection.");
		charm.Value[eValueNumber.VALUE_6] = 0;
		charm.ExecActionOnStart(skill, owner, null);
		check(!charm.IgnoreProtect, "The protection flag persisted after removing the immunity bypass.");
		var values = new Dictionary<eValueNumber, double>
		{
			[eValueNumber.VALUE_1] = 1,
			[eValueNumber.VALUE_3] = 0,
			[eValueNumber.VALUE_5] = 1
		};
		var execution = new ActionExecedData { TargetPartsNumber = 1 };
		charm.AlreadyExecedData = new() { [owner] = new() { [0] = execution } };
		var saved = Random.state;
		try
		{
			Random.InitState(123);
			var before = Random.state;
			BattleManager.Random(0f, 1f);
			var after = Random.state;
			Random.state = before;
			void Execute() => charm.ExecAction(owner, target, 0, null, skill, 0f, null, values);
			state.ModeChangeUnableStateBarrier = true;
			Execute();
			check(!execution.AlreadyExeced && Random.state.Equals(before), "The mode-change guard consumed the chance roll.");
			state.ModeChangeUnableStateBarrier = false;
			Execute();
			check(execution.AlreadyExeced && Random.state.Equals(after), "VALUE_5 must force charm after exactly one random draw.");
			execution.AlreadyExeced = false;
			var one = new ForceHitData(eActionType.CHARM, [0], 1);
			abnormal.AbnormalStateForceHitData.Add(one);
			Execute();
			check(execution.AlreadyExeced && !one.CanUse, "The automatic hit skipped a matching force-hit charge.");
			execution.AlreadyExeced = false;
			values[eValueNumber.VALUE_5] = 0;
			Execute();
			check(!execution.AlreadyExeced, "Charm with zero chance and no remaining force hit succeeded.");
		}
		finally { Random.state = saved; }

		var resist = Blank<ChangeResistIdAction>();
		resist.ActionDetail1 = 1;
		resist.Value = new() { [eValueNumber.VALUE_1] = 90 };
		target.SetAbnormalResistId(0, true);
		IEnumerator Wait() => (IEnumerator)RuntimeBinding.Call(resist, "updateResistId", target, target.AbnormalResistIdSetCount)!;
		var first = Wait();
		check(first.MoveNext() && first.MoveNext(), "Paused resistance expired before the unit became idle-only.");
		state.IdleOnly = true;
		check(!first.MoveNext() && target.AbnormalResistIdSetCount == 2, "IdleOnly must restore the initial resistance.");
		var replaced = Wait();
		check(replaced.MoveNext(), "Replacement lost the initial yield.");
		target.SetAbnormalResistId(0, false);
		check(!replaced.MoveNext() && target.AbnormalResistIdSetCount == 3, "An expired override overwrote its successor.");
	}
}
