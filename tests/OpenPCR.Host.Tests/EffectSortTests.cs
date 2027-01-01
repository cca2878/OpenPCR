using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Battle.Core;
using OpenPCR;
using OpenPCR.Runtime.Api;
using OpenPCR.Runtime.Impl;

internal static class EffectSortTests
{
	private static T Blank<T>() where T : class => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

	private sealed class Effect : SkillEffectCtrl
	{
		internal List<string> Events = [];
		public override void InitializeSort() => Events.Add("init");
		public override void SetPossitionAppearanceType(SkillEffectBase skillEffect, BasePartsData target,
			UnitCtrl owner, Skill skill, eToadTrackType toadTrackType) => Events.Add("place");
		public override void ExecAppendCoroutine(UnitCtrl unit, bool isAbnormal) => Events.Add("start");
		public override void SetSortOrderFront() => Events.Add("front");
		public override void SetSortOrderBack() => Events.Add("back");
	}

	private sealed class Pool(Effect effect) : IBattleEffectPool
	{
		public bool ForceNormalSD => false;
		public SkillEffectCtrl GetEffect(GameObject prefab, UnitCtrl owner) => effect;
		public DamageEffectCtrlBase LoadNumberEffect(GameObject prefab, UnitCtrl owner) => throw new NotSupportedException();
		public void DisappearUnitNumberEffect(UnitCtrl owner) => throw new NotSupportedException();
	}

	internal static void Run(Action<bool, string> check)
	{
		var root = Blank<ExceptUIRoot>();
		var effect = Blank<Effect>();
		var unit = Blank<UnitCtrl>();
		RuntimeBinding.Set(unit, "ComponentSound", Blank<UnitComponentSound>());
		RuntimeBinding.Set(unit, "ComponentSortOrder", Blank<UnitComponentSortOrder>());
		var part = new BasePartsData { Owner = unit };
		var action = Blank<EffectAction>();
		action.ActionDetail1 = 1;
		action.ActionEffectList = [new()];
		var poses = new List<EngineTransformPose>();
		int id = 0;
		EngineSceneNode Node(MonoBehaviour component)
		{
			var go = Blank<GameObject>();
			var transform = (Transform)Activator.CreateInstance(typeof(Transform), true)!;
			poses.Add(new(transform, default, new(1, 1, 1), new(0, 0, 0, 1)));
			return new(new(go, (IntPtr)(++id)), [new(transform, (IntPtr)(++id)), new(component, (IntPtr)(++id))], null,
				new(go, true, false, byte.MaxValue, [new(component, true)]));
		}

		void Execute()
		{
			effect.Events = [];
			effect.OnEffectEnd = null;
			action.ExecAction(unit, part, 0, null, null, 0f, null, null);
		}

		var savedRoot = SingletonMonoBehaviour<ExceptUIRoot>.Instance;
		var savedPool = RuntimeBinding.Get(typeof(ActionParameter), "staticBattleEffectPool");
		SceneScripting.Initialize([Node(root), Node(effect), Node(unit)]);
		try
		{
			PreparedTransformInputs.Initialize(poses);
			RuntimeBinding.Instance(typeof(SingletonMonoBehaviour<>), typeof(ExceptUIRoot), root);
			RuntimeBinding.Set(typeof(ActionParameter), "staticBattleEffectPool", new Pool(effect));
			unit.ComponentSortOrder.IsFront = true;
			Execute();
			check(effect.Events is ["init", "place", "start", "front"] && unit.OnIsFrontFalse != null,
				"A front-layer effect must subscribe after starting.");
			unit.OnIsFrontFalse!();
			check(effect.Events[^1] == "back" && unit.OnIsFrontFalse == null, "Returning the target to the back must be one-shot.");
			Execute();
			effect.OnEffectEnd(effect);
			check(unit.OnIsFrontFalse == null && effect.Events[^1] == "front", "Ending an effect should only detach its listener.");
			unit.ComponentSortOrder.IsFront = false;
			Execute();
			check(effect.Events is ["init", "place", "start", "front", "back"] && unit.OnIsFrontFalse == null,
				"A target already off the front layer should reset the effect immediately.");
			unit.IsDepthBack = true;
			Execute();
			check(effect.Events is ["init", "place", "start"] && effect.OnEffectEnd == null,
				"A depth-back target must skip the sort subscription.");
		}
		finally
		{
			RuntimeBinding.Set(typeof(ActionParameter), "staticBattleEffectPool", savedPool);
			RuntimeBinding.Instance(typeof(SingletonMonoBehaviour<>), typeof(ExceptUIRoot), savedRoot);
			PreparedTransformInputs.EndSession();
			SceneScripting.EndSession();
		}
	}
}
