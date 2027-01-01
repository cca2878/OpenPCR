using System;
using System.Collections.Generic;
using OpenPCR.Runtime.Impl;
using Random = OpenPCR.Runtime.Api.Random;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Battle.Core;
using OpenPCR;

internal static class DamagePipelineTests
{
	private static T Blank<T>() where T : class => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

	private sealed class Log : IBattleLog
	{
		internal readonly List<(int type, long damage, long hp)> Events = [];
		internal readonly List<(long amount, long hp)> Heals = [];
		public void AppendBattleLog(eBattleLogType category, int type, long value, long currentValue,
			int duration, int actionId, int value2, int value3, UnitCtrl source, UnitCtrl target)
		{
			if (category == eBattleLogType.SET_DAMAGE)
				Events.Add((type, value, currentValue));
			if (category == eBattleLogType.SET_RECOVERY)
				Heals.Add((value, currentValue));
		}
	}

	private static UnitCtrl Unit(BattleManager manager, Log? log = null)
	{
		var unit = Blank<UnitCtrl>();
		unit.BossPartsList = [];
		RuntimeBinding.Set(unit, "ComponentParameter", new UnitComponentParameter(null));
		RuntimeBinding.Set(unit, "ComponentParameterClamped", new UnitComponentParameterClamped(-1, false));
		RuntimeBinding.Set(unit, "ComponentState", Blank<UnitComponentState>());
		RuntimeBinding.Set(unit, "ComponentMultiPartsBoss", new UnitComponentMultiPartsBoss(unit));
		RuntimeBinding.Set(unit, "ComponentAbnormal", new UnitComponentAbnormal(unit, manager, null));
		RuntimeBinding.Set(unit, "ComponentDamageControl", new UnitComponentDamageControl(unit, manager, log, null));
		unit.ComponentAbnormal.RegisterComponentSet(unit);
		unit.ComponentDamageControl.RegisterComponentSet(unit);
		unit.ComponentParameterClamped.RegisterComponentSet(unit);
		return unit;
	}

	internal static void Run(Action<bool, string> check)
	{
		CheckDodgeRecovery(check);
		CheckParts(check);
		CheckRatesAndSupport(check);
		var saved = Random.state;
		try
		{
			CheckAttack(check);
			CheckMiss(check);
			CheckDisplay(check);
			CheckRecovery(check);
			CheckFieldAndRatio(check);
		}
		finally { Random.state = saved; }
	}

	private static void CheckRatesAndSupport(Action<bool, string> check)
	{
		var unit = Unit(Blank<BattleManager>());
		var parameter = unit.ComponentParameter;
		var rates = unit.ComponentParameterClamped;
		parameter.Hp = 3;
		parameter.MaxHp = 5;
		parameter.MaxHpAfterPassive = 4;
		check(parameter.LifeAmount == 0.75f && parameter.MaxLifeAmount == 1.25f, "Gauge ratios need the post-passive HP denominator.");
		parameter.ApplyEnhanceValue(eParamType.PHYSICAL_DAMAGE_UP_PERCENT, 150, true, false, UnitDefine.eParameterEnhanceType.ROLE);
		parameter.ApplyEnhanceValue(eParamType.MAGIC_DAMAGE_UP_PERCENT, 275, true, false, UnitDefine.eParameterEnhanceType.ROLE);
		check(rates.PhysicalDamageUpPercentOrMin == 101.5 && rates.MagicDamageUpPercentOrMin == 102.75,
			"Role damage bonuses must keep separate physical and magic rates.");
		parameter.AdditionalWholeDamageUpPermyriad = 125;
		check(rates.PhysicalDamageUpPercentOrMin == 102.75 && rates.MagicDamageUpPercentOrMin == 104,
			"The common permyriad bonus must feed both damage rates.");
		parameter.AdditionalWholeDamageUpPermyriad = -10200;
		check(rates.PhysicalDamageUpPercentOrMin == 0 && rates.MagicDamageUpPercentOrMin == 0.75,
			"The negative damage-rate clamp must apply to the final sum.");
		parameter.InitParamValue(true);
		check(parameter.StartHpWithoutPassive == 3 && rates.PhysicalDamageUpPercentOrMin == 100 && rates.MagicDamageUpPercentOrMin == 100,
			"Passive initialization did not restore initial damage rates.");

		check(BattleUtil.IsCheckSupportChara(eBattleCategory.HUNT_QUEST_REHEARSAL) &&
			BattleUtil.IsCheckSupportChara(eBattleCategory.EMPRESS_BOSS_BATTLE) &&
			!BattleUtil.IsCheckSupportChara(eBattleCategory.LABYRINTH), "Wrong support categories.");
		var saved = Singleton<Elements.Data.TempData>.Instance;
		var temp = Blank<Elements.Data.TempData>();
		temp.SupportQuestStartParam = new() { ViewerId = 77, UnitId = 105001 };
		RuntimeBinding.Instance(typeof(Singleton<>), typeof(Elements.Data.TempData), temp);
		try
		{
			check(BattleUtil.IsQuestSupportUnit(eBattleCategory.INVASION_SINGLE, 105001) &&
				BattleUtil.IsQuestSupportUnit(eBattleCategory.INVASION_SINGLE_REHEARSAL, 105001) &&
				BattleUtil.IsQuestSupportUnit(eBattleCategory.INVASION_TRIPLE, 105001) &&
				BattleUtil.IsQuestSupportUnit(eBattleCategory.INVASION_TRIPLE_REHEARSAL, 105001) &&
				!BattleUtil.IsQuestSupportUnit(eBattleCategory.MRE_BOSS, 105001), "Invasion support admission used the wrong categories.");
			check(BattleUtil.TryGetSupportOwnerViewerId(eBattleCategory.INVASION_TRIPLE_REHEARSAL, 105001, out long owner) && owner == 77,
				"An eligible quest support lost its owner.");
			check(!BattleUtil.TryGetSupportOwnerViewerId(eBattleCategory.QUEST, 105002, out owner) && owner == 0 &&
				!BattleUtil.TryGetSupportOwnerViewerId(eBattleCategory.CLAN_BATTLE, 105001, out owner) && owner == 0,
				"Another unit or a clan-battle participant inherited a quest support owner.");
			temp.SupportQuestStartParam.ViewerId = 0;
			check(!BattleUtil.IsQuestSupportUnit(eBattleCategory.QUEST, 105001) &&
				!BattleUtil.TryGetSupportOwnerViewerId(eBattleCategory.QUEST, 105001, out owner) && owner == 0,
				"A missing viewer ID produced a support unit.");
			try
			{
				BattleUtil.TryGetSupportOwnerViewerId(eBattleCategory.EMPRESS_BOSS_BATTLE, 105001, out _);
				check(false, "An unavailable story raid attempted support lookup.");
			}
			catch (OutOfBoundaryException error) { check(error.Member.Contains("support"), error.Message); }
		}
		finally { RuntimeBinding.Instance(typeof(Singleton<>), typeof(Elements.Data.TempData), saved); }
	}

	private static void CheckParts(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		var log = new Log();
		var target = Unit(manager);
		var source = Unit(manager);
		var body = new BasePartsData { Owner = target };
		var part = Blank<PartsData>();
		part.Owner = target;
		part.AttachmentNamePairList = [];
		RuntimeBinding.Set(part, "additionalBuffDictionary", new Dictionary<BuffParamKind, long>());
		body.SetBuffDebuff(true, 110, BuffParamKind.DEF, source, log, false);
		part.SetBuffDebuff(true, 70, BuffParamKind.DEF, source, log, false);
		part.SetBuffDebuff(true, 30, BuffParamKind.DEF, source, log, true);
		check(body.GetDefZero() == 110 && body.GetDefZeroForDamagedEnergy() == 110 &&
			part.GetDefZero() == 100 && part.GetDefZeroForDamagedEnergy() == 100,
			"Body and part damage/TP defense values should stay independent.");
		part.SetBuffDebuff(false, 90, BuffParamKind.DEF, source, log, false);
		check(part.GetDefZero() == 30 && part.GetDefZeroForDamagedEnergy() == 30,
			"Part base defense must clamp to zero before the additional bonus.");
		foreach (var current in new BasePartsData[] { body, part })
		{
			try
			{
				current.SetBuffDebuff(true, 30, BuffParamKind.DEBUFF_ENHANCE, source, log, false);
				check(false, "Accepted unsupported parameter 210.");
			}
			catch (OutOfBoundaryException error) { check(error.Member.Contains("210"), error.Message); }
		}

		target.ComponentMultiPartsBoss.BossPartsListForBattle.Add(part);
		var trigger = Blank<TriggerAction>();
		trigger.ActionDetail1 = 9;
		trigger.ExecActionOnStart(new Skill(), target, null);
		part.BreakPoint = 1L << 32;
		target.ComponentState.OnUpdateWhenIdle(0f);
		check(!part.IsBreak, "Break detection truncated the upper 32 bits of the break point.");
		part.BreakPoint = 10;
		part.SetDamage(10, source);
		check(part.BreakPoint == 0 && ReferenceEquals(part.BreakSource, null), "Exact depletion incorrectly credited a break.");
		part.SetDamage(1, source);
		check(part.BreakPoint == 0 && ReferenceEquals(part.BreakSource, source), "A negative break point lost its source.");
		target.ComponentAbnormal.EnableAbnormalState(eAbnormalState.PARTS_NO_DAMAGE, true);
		part.BreakPoint = 10;
		part.SetDamage(12, target);
		check(part.BreakPoint == 10 && ReferenceEquals(part.BreakSource, source), "Damage bypassed the part guard.");

		var cursor = Blank<MultiTargetCursor>();
		EngineObjectIdentity.Bind(cursor, (IntPtr)1);
		try
		{
			part.MultiTargetCursor = cursor;
			part.IsBreak = true;
			target.IsBoss = true;
			int callbacks = 0;
			target.ComponentState.OnBreakAll = () => callbacks++;
			part.SetBreak(true, null, false);
			check(target.ComponentState.IsOnBreakAllCallWhenGameStartDone && callbacks == 0,
				"A break during setup must defer the all-parts callback.");
			target.ComponentState.GameStartDone = true;
			part.SetBreak(true, null, false);
			check(callbacks == 1, "The all-parts callback was lost after setup.");
		}
		finally { EngineObjectIdentity.Unbind(cursor); }
	}

	private static void CheckRecovery(Action<bool, string> check)
	{
		var log = new Log();
		var unit = Unit(Blank<BattleManager>(), log);
		unit.ComponentParameter.Hp = 980;
		unit.ComponentParameter.MaxHp = unit.ComponentParameter.MaxHpAfterPassive = 1000;
		unit.ComponentAbnormal.EnableAbnormalState(eAbnormalState.DECREASE_HEAL, true);
		unit.ComponentAbnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.DECREASE_HEAL].MainValue = 0.25;
		double observed = 0;
		unit.ComponentDamageControl.OnRecoverListForChangeSpeedDisableByMaxHp.Add(1, rate => observed = rate);
		unit.ComponentDamageControl.SetRecovery(81, 35, eInhibitHealType.PHYSICS, unit, false, null,
			_healDownValue: 0.5, _isEffect: false, _useNumberEffect: false);
		check(log.Heals is [(43, 1023)] && unit.ComponentParameter.Hp == 1000 && observed == 1,
			"Recovery must truncate each component separately, log overhealing, then notify with the capped HP ratio.");
		unit.ComponentParameter.Hp = 0;
		unit.ComponentDamageControl.SetRecovery(100, 0, eInhibitHealType.NO_EFFECT, unit, false, null,
			_isEffect: false, _useNumberEffect: false);
		check(log.Heals.Count == 1 && unit.ComponentParameter.Hp == 0, "An ordinary heal revived a dead unit.");
		unit.ComponentDamageControl.SetRecovery(100, 0, eInhibitHealType.NO_EFFECT, unit, false, null,
			_isEffect: false, _isRevival: true, _useNumberEffect: false);
		check(log.Heals is [(43, 1023), (100, 100)] && observed == 0.1, "A revival without healing inhibition lost HP.");
	}

	private static void CheckFieldAndRatio(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		RuntimeBinding.Set(manager, "battleProcessor", Blank<ArenaBattleProcessor>());
		RuntimeBinding.Set(manager, "allLogBarrierStartValue", 1000000L);
		var source = Unit(manager);
		var log = new Log();
		var target = Unit(manager, log);
		target.DisableFlash = true;
		target.ComponentParameter.MaxHp = target.ComponentParameter.Hp = 10000;
		target.ComponentAbnormal.EnableAbnormalState(eAbnormalState.ALL_FEAR, true);
		var part = new BasePartsData { Owner = target };
		var field = Blank<AttackFieldData>();
		field.Source = source;
		field.TargetList = [part];
		field.Value = 1000;
		field.DamageType = DamageData.eDamageType.NONE;
		field.OnRepeat();
		check(log.Events is [(23, 10, 9990)], "A neutral field must default to one percent damage.");
		field.IsWeakTypeDamage = true;
		target.ComponentParameter.MagicDef = 200;
		source.ComponentParameter.AdditionalPhysicalDamageUpPermyriad = 2500;
		field.OnRepeat();
		check(log.Events[^1] == (21, 1250, 8740), "A weak-type field failed to use the lower defense and physical bonus.");
		target.ComponentParameter.Def = 500;
		target.ComponentParameter.MagicDef = 0;
		source.ComponentParameter.AdditionalMagicDamageUpPermyriad = 1000;
		field.OnRepeat();
		check(log.Events[^1] == (22, 1100, 7640), "A weak-type field failed to switch to magic.");

		// Stop inside the defeat callback before the scene starts the death animation.
		var defeated = new OperationCanceledException();
		EngineObjectIdentity.Bind(source, (IntPtr)1);
		target.ComponentParameter.Hp = 1000;
		var ratio = Blank<RatioDamageAction>();
		ratio.Initialize();
		ratio.ActionDetail1 = 2;
		ratio.ActionDetail2 = (int)DamageData.eDamageType.NONE;
		ratio.ActionExecTimeList = [new()];
		ratio.ActionWeightSum = 1;
		ratio.IgnoreTriggerCausedByTrigger = true;
		ratio.OnDefeatEnemy = () => throw defeated;
		var skill = new Skill { ActionParameters = [ratio] };
		ratio.ExecActionOnStart(skill, source, null);
		try
		{
			ratio.ExecAction(source, part, 0, null, skill, 0f, null,
				new() { [eValueNumber.VALUE_1] = 100, [eValueNumber.VALUE_3] = 0 });
			check(false, "Lethal ratio damage skipped the defeat callback.");
		}
		catch (OperationCanceledException e) when (ReferenceEquals(e, defeated))
		{
			check(target.ComponentParameter.Hp == 0 && target.ComponentDamageControl.KillBonusTarget == source,
				"The defeat callback ran before lethal damage or kill-credit assignment.");
		}
		finally { EngineObjectIdentity.Unbind(source); }
	}

	private static void CheckAttack(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		RuntimeBinding.Set(manager, "battleProcessor", Blank<ArenaBattleProcessor>());
		RuntimeBinding.Set(manager, "allLogBarrierStartValue", 100L);
		RuntimeBinding.Set(manager, "allLogBarrierEffectValue", 300L);
		var log = new Log();
		var source = Unit(manager);
		var target = Unit(manager, log);
		EngineObjectIdentity.Bind(source, (IntPtr)1);
		target.ComponentParameter.MaxHp = target.ComponentParameter.Hp = 10000;
		target.ComponentParameter.AdditionalWholeDamageCutPermyriad = 2500;
		var part = new BasePartsData { Owner = target };
		var action = Blank<AttackAction>();
		action.ActionId = 123;
		action.Initialize();
		action.TotalDamageDictionary = new();
		action.CriticalDataDictionary = new();
		action.AllSealDamageCutExecValueDic = new();
		action.AlreadyTriggeredActions = [];
		action.AlreadyTriggeredTargetDictionary = new();
		action.ReductionDamageAtkDictionary = new();
		action.ReductionDamageMgcDictionary = new();
		action.ReductionDamageAllDictionary = new();
		action.ReductionDamageAtkDictionaryForEnergy = new();
		action.ReductionDamageMgcDictionaryForEnergy = new();
		action.ReductionDamageAllDictionaryForEnergy = new();
		action.ExecedMultiBossList = [];
		RuntimeBinding.Set(action, "TotalDamageDictionaryForFollowUpDamage", new Dictionary<BasePartsData, long>());
		var skill = new Skill { SkillId = 1, ActionParameters = [action], AweValue = 1, DamagedPartsList = [], CriticalPartsList = [] };
		source.ComponentAbnormal.TranscendDamageListForSkillAction.Add(new() { TranscendRate = 0.25, TranscendLimit = 200 });
		var data = new DamageData
		{
			Target = part,
			Source = source,
			ActionType = eActionType.ATTACK,
			DamageType = DamageData.eDamageType.ATK,
			Damage = 800,
			TotalDamageForLogBarrier = 800,
			LogBarrierExpectedDamage = 800,
			LogBarrierExpectedDamageForEnergyCalc = 400,
			IgnoreStrikeBackAndAllUnitDamageCutTrigger = true
		};
		var limits = new List<long>();
		long Apply()
		{
			limits.Clear();
			return target.ComponentDamageControl.SetDamage(data, true, action.ActionId, _hasEffect: false, _skill: skill,
				_energyAdd: false, _noMotion: true, _upperLimitFunc: (amount, _) => { limits.Add(amount); return amount; });
		}

		Random.InitState(777);
		var before = Random.state;
		BattleManager.Random(0f, 1f);
		var after = Random.state;
		Random.state = before;
		check(Apply() == 345 && limits is [345, 172] && Random.state.Equals(after),
			"The first global barrier must not trigger action 132 or skip the critical roll.");
		manager.NewAllLogBarrierEnabled = true;
		check(Apply() == 432 && limits is [432, 259], "Both damage and energy must receive the same action 132 bonus.");
		check(log.Events is [(21, 345, 9655), (21, 432, 9223)] && action.TotalDamageDictionaryForFollowUpDamage[part] == 777,
			"Attack damage accumulation or log order changed.");
		target.ComponentAbnormal.EnableAbnormalState(eAbnormalState.GUARD_BOTH, true);
		target.ComponentAbnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.DAMAGE_RESISTANCE_BOTH].MainValue = 500;
		check(Apply() == 0 && action.TotalDamageDictionaryForFollowUpDamage[part] == 1209,
			"Attack totals must accumulate before shields absorb damage.");
		action.ReadyAction(source, null, skill);
		check(action.TotalDamageDictionaryForFollowUpDamage.Count == 0, "Attack damage survived ReadyAction.");
		target.ComponentAbnormal.EnableAbnormalState(eAbnormalState.CUT_ATK_DAMAGE, true);
		target.ComponentAbnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.CUT_ATK_DAMAGE].MainValue = 50;
		data.ActionType = eActionType.FORCE_HP_CHANGE;
		data.IgnoreDef = true;
		check(Apply() == 600 && limits is [600, 600], "Ignoring damage cut should bypass physical cut while retaining the whole damage multiplier.");
		data.ActionType = eActionType.FOLLOW_UP_DAMAGE;
		try
		{
			Apply();
			check(false, "Accepted action 134 via SetDamage.");
		}
		catch (OutOfBoundaryException error) { check(error.Member.Contains("134"), error.Message); }
		EngineObjectIdentity.Unbind(source);
	}

	private sealed class MissTarget : BasePartsData
	{
		public float Dodge;
		public readonly List<string> Events = [];
		public override float GetDodgeRate(long accuracy) => Dodge;
		public override void SetMissAtk(UnitCtrl source, eMissLogType type, eDamageEffectType effectType, float scale) =>
			Events.Add(type.ToString());
	}

	private static void CheckMiss(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		var source = Unit(manager);
		var target = new MissTarget { Owner = Unit(manager), Dodge = 1f };
		target.Owner.ComponentDamageControl.OnDodge = () => target.Events.Add("OnDodge");
		var attack = Blank<AttackAction>();
		attack.ActionExecTimeList = [new()];
		var skill = new Skill();
		bool Miss() => (bool)RuntimeBinding.Call(attack, "judgeMiss", target, source, 0, skill, AttackActionBase.eAttackType.PHYSICAL)!;
		Random.InitState(321);
		var before = Random.state;
		BattleManager.Random(0f, 1f);
		var first = Random.state;
		BattleManager.Random(0f, 1f);
		var second = Random.state;
		Random.state = before;
		check(Miss() && target.Events is ["DODGE_ATTACK", "OnDodge"] && Random.state.Equals(first), "Normal dodge consumed the wrong roll or reversed its callbacks.");
		target.Events.Clear();
		Random.state = before;
		skill.CountBlind = true;
		skill.CountBlindType = AttackActionBase.eAttackType.PHYSICAL;
		check(Miss() && target.Events is ["OnDodge", "DODGE_ATTACK_DARK"] && Random.state.Equals(first), "Count blind must roll once before dispatching OnDodge.");
		target.Events.Clear();
		Random.state = before;
		skill.CountBlind = false;
		target.Dodge = 0f;
		source.ComponentAbnormal.EnableAbnormalState(eAbnormalState.PHYSICS_DARK, true);
		check(Miss() && target.Events is ["DODGE_ATTACK_DARK", "OnDodge"] && Random.state.Equals(second), "Matching darkness must draw a second roll.");
	}

	private static void CheckDisplay(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		EngineObjectIdentity.Bind(manager, (IntPtr)1);
		RuntimeBinding.Set(manager, "tempData", Blank<Elements.Data.TempData>());
		var target = Unit(manager);
		RuntimeBinding.Set(manager, "BlackOutUnitList", new List<UnitCtrl> { target });
		var part = new BasePartsData { Owner = target, TotalDamage = 99, UbAttackHitCount = 1 };
		part.SetBattleManager(manager);
		check(!part.JudgeShowTotalDamage(), "Single-hit total displayed without UB skip.");
		manager.IsUbSkipMode = true;
		check(part.JudgeShowTotalDamage(), "Skipped UB did not display a single-hit total.");
		part.ShowFollowUpDamage(target);
		part.UbFollowUpDamage.Add(1);
		try
		{
			part.ShowFollowUpDamage(target);
			check(false, "Accepted UB follow-up damage.");
		}
		catch (OutOfBoundaryException error) { check(error.Member.Contains("134"), error.Message); }
		manager.IsEnemyUbOrAwakePlaying = true;
		check(!part.JudgeShowTotalDamage(), "Enemy UB should suppress the skip exception.");
		part.IncrementUbAttackHitCount();
		check(part.JudgeShowTotalDamage(), "A multi-hit UB lost its total.");
		part.ResetTotalDamage();
		check(part.TotalDamage == 0 && part.UbAttackHitCount == 0 && part.UbFollowUpDamage.Count == 0, "ResetTotalDamage left stale per-part data.");
		check(part.TalentWeaknessIds.Count == 0, "A missing weakness table produced a weakness.");
		part.SetTalentWeakness(new() { [4] = 101, [3] = 100, [5] = 120, [2] = 0 });
		check(part.TalentWeaknessIds is [4, 5], "Only multipliers above 100% should count as weaknesses.");
		var control = target.ComponentDamageControl;
		var data = new DamageData { Target = part };
		void Apply() => RuntimeBinding.Call(control, "createDamageEffectFromSetDamageImpl", data, true, null, false, 99L, false);
		int Offset() => (int)RuntimeBinding.Get(control, "hitEffectSortOffset")!;
		ScriptingTime.Initialize(default, 1f);
		try
		{
			manager.IsEnemyUbOrAwakePlaying = false;
			Apply();
			check(Offset() == 0, "A skipped UB advanced the per-hit sort offset.");
			manager.IsEnemyUbOrAwakePlaying = true;
			Apply();
			check(Offset() == 1, "An enemy UB lost its per-hit sort offset.");
		}
		finally
		{
			ScriptingTime.EndSession();
			EngineObjectIdentity.Unbind(manager);
		}
	}

	private static void CheckDodgeRecovery(Action<bool, string> check)
	{
		var manager = Blank<BattleManager>();
		var source = Unit(manager);
		var target = Unit(manager);
		var part = new BasePartsData { Owner = target };
		var abnormal = target.ComponentAbnormal;
		// Observe damage in the upper-limit callback, before fear suppresses TP gain.
		abnormal.EnableAbnormalState(eAbnormalState.ALL_FEAR, true);
		long Recover(DamageData.eDamageType type)
		{
			long observed = -1;
			target.ComponentDamageControl.RecoverDodgeTP(type, 123, eActionType.ATTACK, false, 800, 800, false,
				source, false, part, 0, (damage, _) => observed = damage, null, 1, true, null);
			return observed;
		}

		RuntimeBinding.Set(manager, "allLogBarrierStartValue", 800L);
		target.ComponentParameter.AdditionalWholeDamageCutPermyriad = -100;
		check(Recover(DamageData.eDamageType.ATK) == 800, "Negative whole damage cut should clamp to zero.");
		target.ComponentParameter.AdditionalWholeDamageCutPermyriad = 2500;
		check(Recover(DamageData.eDamageType.ATK) == 600, "Dodge recovery missed the 25% whole damage cut.");
		abnormal.EnableAbnormalState(eAbnormalState.CUT_ATK_DAMAGE, true);
		abnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.CUT_ATK_DAMAGE].MainValue = 25;
		abnormal.EnableAbnormalState(eAbnormalState.CUT_ALL_DAMAGE, true);
		abnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.CUT_ALL_DAMAGE].MainValue = 20;
		check(Recover(DamageData.eDamageType.ATK) == 360 && Recover(DamageData.eDamageType.MGC) == 480,
			"Physical and general cuts must multiply independently of the whole damage cut.");

		abnormal.EnableAbnormalState(eAbnormalState.LOG_ALL_BARRIER, true);
		var barrier = abnormal.AbnormalStateCategoryDataDictionary[eAbnormalStateCategory.LOG_ALL_BARRIR];
		barrier.SubValue = 50;
		barrier.MainValue = 100;
		RuntimeBinding.Set(manager, "allLogBarrierStartValue", 100L);
		RuntimeBinding.Set(manager, "allLogBarrierEffectValue", 300L);
		check(Recover(DamageData.eDamageType.ATK) == 95, "The global log barrier should run first.");
		manager.NewAllLogBarrierEnabled = true;
		check(Recover(DamageData.eDamageType.ATK) == 103, "The global log barrier should run last.");
		abnormal.EnableAbnormalState(eAbnormalState.PHYSICS_DODGE, true);
		check(Recover(DamageData.eDamageType.ATK) == -1, "Guaranteed dodge should bypass the upper limit callback.");
	}
}
