using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Elements;
using OpenPCR;
using OpenPCR.AnimKit;
using OpenPCR.Runtime.Api;
using OpenPCR.Runtime.Impl;
using OpenPCR.UICompat;

internal static class EffectPauseTests
{
	private sealed class SpineEffect : AnimKitNormalEffect
	{
		internal SpineEffect(BattleAnimKitController spine) => unitSpineController = spine;
	}

	private sealed class BattleController : BattleAnimKitController
	{
		internal void Register() => EntryCallBack();
	}

	private static void CheckUpdateCallbacks(Action<bool, string> check)
	{
		var data = new SkeletonData();
		var controller = (BattleController)RuntimeHelpers.GetUninitializedObject(typeof(BattleController));
		controller.timeScale = 1f;
		controller.valid = true;
		controller.skeleton = new Skeleton(data);
		controller.state = new OpenPCR.AnimKit.AnimationState(new AnimationStateData(data));
		controller.Register();
		var primary = controller.state.SetAnimation(0, new OpenPCR.AnimKit.Animation("primary", [], 2f), false);
		controller.state.SetAnimation(1, new OpenPCR.AnimKit.Animation("short", [], 0.1f), false);
		check(controller.IsPlayAnime && controller.AnimeName == "primary", "Battle start callback did not capture track zero.");
		ScriptingTime.Initialize(new(default, new(1, 4, 1), default, default, 1), 1f);
		try
		{
			controller.Update();
			check(primary.time == 0, "Automatic animation update must be opt-in.");
			controller.CallUpdate = true;
			controller.Update();
			check(primary.time == 0.25f, "CallUpdate did not dispatch the inherited update.");
			check(!controller.IsPlayAnime, "Secondary track completion must clear the battle controller's playback flag.");
		}
		finally { ScriptingTime.EndSession(); }
	}

	internal static void Run(Action<bool, string> check)
	{
		CheckUpdateCallbacks(check);
		check(!AbromalStateIconController.HasStatusIcon(eStateIconType.NONE) &&
			!AbromalStateIconController.HasStatusIcon(eStateIconType.INVALID_VALUE), "Invalid status icon accepted.");
		check(AbromalStateIconController.HasStatusIcon(eStateIconType.TRANSCEND_DAMAGE), "An unloaded atlas filtered a valid icon.");
		var type = typeof(AbromalStateIconController);
		var previous = RuntimeBinding.Get(type, "staticStatusIconIdSet");
		try
		{
			RuntimeBinding.Set(type, "staticStatusIconIdSet", new HashSet<int> { (int)eStateIconType.HASTE });
			check(AbromalStateIconController.HasStatusIcon(eStateIconType.HASTE) &&
				!AbromalStateIconController.HasStatusIcon(eStateIconType.TRANSCEND_DAMAGE), "Status lookup ignored the atlas IDs.");
		}
		finally { RuntimeBinding.Set(type, "staticStatusIconIdSet", previous); }

		static T Shell<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
		var owner = Shell<GameObject>();
		var position = Shell<TweenPosition>();
		var rotation = Shell<TweenRotation>();
		var animator = Shell<Animator>();
		var lone = Shell<TweenPosition>();
		var render = Shell<TweenPosition>();
		bool callbackFree = true;
		PreparedEffectInputs.BindRendererOnlyTweener(render, () => callbackFree);
		object[] parts = [position, rotation, animator, lone];
		var enabled = new Dictionary<object, bool>(ReferenceEqualityComparer.Instance);
		foreach (var component in parts) enabled[component] = true;
		var order = new List<(object, bool)>();
		EngineSceneActivity State() => new(owner, true, false, byte.MaxValue,
			parts.Select(p => new EngineBehaviourRegistration(p, enabled[p])).ToArray());
		SceneScripting.Initialize([new(new(owner, (IntPtr)1),
			[new(Shell<Transform>(), (IntPtr)2), .. parts.Select((p, i) => new EngineSceneObject(p, (IntPtr)(i + 3)))], null, State())]);
		try
		{
			PreparedSceneOperations.Initialize(_ => throw new NotSupportedException(), (_, _) => throw new NotSupportedException(),
				getEnabled: obj => enabled[obj], setEnabled: (obj, value) =>
				{
					order.Add((obj, value));
					enabled[obj] = value;
					SceneScripting.PublishActivity([State()]);
				});
			var spine = Shell<BattleAnimKitController>();
			spine.state = new OpenPCR.AnimKit.AnimationState(new AnimationStateData(new SkeletonData()));
			var regular = new SkillEffectCtrl();
			var normal = new SpineEffect(spine) { TweenPosition = lone };
			foreach (var effect in new SkillEffectCtrl[] { regular, normal })
			{
				effect.TweenerList = [null!, position, render, Shell<TweenPosition>()];
				effect.TweenRotList = [null!, rotation];
				effect.AnimatorList = [animator, null!];
				order.Clear();
				effect.Pause();
				check(ReferenceEquals(effect, regular) || spine.IsPause, "Spine effect did not pause.");
				effect.Resume();
				var expected = ReferenceEquals(effect, regular) ? parts.Take(3) : new object[] { lone, position, rotation, animator };
				check(order.SequenceEqual(expected.Select(o => (o, false)).Concat(expected.Select(o => (o, true)))),
					"Effect animation order or Unity null filtering changed.");
				check(!spine.IsPause, "Spine effect failed to resume.");
			}
			callbackFree = false;
			bool rejected = false;
			try { regular.Pause(); }
			catch (InvalidOperationException error) when (error.Message.Contains("callbacks", StringComparison.Ordinal)) { rejected = true; }
			check(rejected, "A projected effect tweener acquired an unobserved completion callback.");
		}
		finally
		{
			PreparedSceneOperations.EndSession();
			SceneScripting.EndSession();
		}
	}
}
