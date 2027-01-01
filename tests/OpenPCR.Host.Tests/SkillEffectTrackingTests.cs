using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Battle.Core;
using OpenPCR;
using OpenPCR.AnimKit;
using OpenPCR.Runtime.Api;
using OpenPCR.Runtime.Impl;

internal static class SkillEffectTrackingTests
{
	private sealed class Part : BasePartsData
	{
		internal Vector3 Position;
		public override Vector3 GetPosition() => Position;
		public override Vector3 GetBottomTransformPosition() => Position;
	}

	private sealed class Effect : SkillEffectCtrl
	{
		internal int PostCalls;
		internal Effect() => particleRendererDictionary = new();
		protected override void setSortOrderBackPostProcess() => PostCalls++;
	}

	private static T Shell<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

	public class BlackoutProbe : DispatchProxy
	{
		internal readonly List<string> Calls = [];
		internal UnitCtrl? Owner;
		protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
		{
			switch (targetMethod?.Name)
			{
				case nameof(IBattleManagerForSkillEffectCtrl.AppendCoroutine):
					Calls.Add(((ePauseType)args![1]!).ToString());
					Owner = (UnitCtrl?)args[2];
					return null;
				case "get_IsUbSkippingDuringBlackout":
					Calls.Add("skip");
					return true;
				default:
					throw new InvalidOperationException(targetMethod?.Name);
			}
		}
	}

	private static void CheckFirearm(Action<bool, string> check)
	{
		check(AnimKitDefine.GetAnimeName(eAnimKitCharacterAnimeId.MINI_BANNER, 100101, 0) == "100101_mini_banner" &&
			AnimKitDefine.GetAnimeName(eAnimKitCharacterAnimeId.MINI_BANNER, 100101, 1) == "000000_mini_banner", "Mini banner prefix changed.");
		check(AnimKitDefine.GetAnimeName(eAnimKitCharacterAnimeId.CINEMA, 100101, 0, 47) == "100101_cinema_battle_unit_0047" &&
			AnimKitDefine.GetAnimeName(eAnimKitCharacterAnimeId.CINEMA, 100101, 1, 47) == "000000_cinema_battle_unit_0047", "Cinema prefix or animation index changed.");
		var manager = DispatchProxy.Create<IBattleManagerForSkillEffectCtrl, BlackoutProbe>();
		var probe = (BlackoutProbe)manager;
		var previous = RuntimeBinding.Get(typeof(SkillEffectCtrl), "staticBattleManager");
		try
		{
			RuntimeBinding.Set(typeof(SkillEffectCtrl), "staticBattleManager", manager);
			var owner = Shell<UnitCtrl>();
			var spine = Shell<BattleAnimKitController>();
			var shot = new AnimKitFireArm { Skill = Shell<Skill>(), WalkEffectPrefab = [Shell<GameObject>()] };
			RuntimeBinding.Set(shot, "owner", owner);
			RuntimeBinding.Set(shot, "unitSpineController", spine);
			RuntimeBinding.Set(shot, "skillId", 12345);
			RuntimeBinding.Set(spine, "AnimeName", spine.ConvertAnimeIdToAnimeName(eAnimKitCharacterAnimeId.SUMMON_SKILL_EFFECT_WALK, 12345));
			foreach (float duration in new[] { 0f, 1f })
			{
				probe.Calls.Clear();
				shot.Skill.BlackOutTime = duration;
				RuntimeBinding.Call(shot, "startMove");
				var smoke = (List<SkillEffectCtrl>)RuntimeBinding.Get(shot, "effectSmokeList")!;
				check(string.Join(",", probe.Calls) == "SYSTEM,skip" && smoke.Count == 0 && ReferenceEquals(probe.Owner, duration > 0f ? owner : null),
					"UB skip must register projectile movement before suppressing smoke creation.");
			}
		}
		finally { RuntimeBinding.Set(typeof(SkillEffectCtrl), "staticBattleManager", previous); }
	}

	internal static void Run(Action<bool, string> check)
	{
		CheckFirearm(check);
		var manager = Shell<BattleManager>();
		RuntimeBinding.Set(manager, "DeltaTime", 0.25f);
		var previous = RuntimeBinding.Get(typeof(SkillEffectCtrl), "staticBattleManager");
		var unit = Shell<UnitCtrl>();
		var state = Shell<UnitComponentState>();
		var abnormal = Shell<UnitComponentAbnormal>();
		abnormal.ToadDatas = [];
		RuntimeBinding.Set(unit, "ComponentAbnormal", abnormal);
		RuntimeBinding.Set(unit, "ComponentState", state);
		var effect = new Effect { IsFront = true };
		var spine = Shell<BattleAnimKitController>();
		var mode = Shell<BattleAnimKitController>();
		var nodes = new List<EngineSceneNode>();
		var poses = new List<EngineTransformPose>();
		int id = 0;
		Transform Node(MonoBehaviour target, EngineVector position, EngineVector scale)
		{
			var root = Shell<GameObject>();
			var tf = Shell<Transform>();
			nodes.Add(new(new(root, (IntPtr)(++id)), [new(tf, (IntPtr)(++id)), new(target, (IntPtr)(++id))], null,
				new(root, true, false, byte.MaxValue, [new(target, true)])));
			poses.Add(new(tf, position, scale, new(0, 0, 0, 1)));
			return tf;
		}
		unit.RotateCenter = Node(unit, default, new(1, 1, 1));
		var current = Node(effect, new(2, 6, 11), new(2, 5, 4));
		Node(spine, new(4, 6, 8), new(2, 3, 1));
		Node(mode, new(7, 8, 9), new(-1, 2, 1));
		unit.UnitSpineCtrl = spine;
		unit.UnitSpineCtrlModeChange = mode;
		unit.MotionPrefix = -1;
		var data = new SkeletonData();
		var bones = (ExposedList<BoneData>)RuntimeBinding.Get(data, "bones")!;
		bones.Add(new(0, "Head", null!));
		bones.Add(new(1, "Center", null!));
		spine.skeleton = new Skeleton(data);
		mode.skeleton = new Skeleton(data);
		var head = unit.StateBone = spine.skeleton.FindBone("Head");
		var center = unit.CenterBone = spine.skeleton.FindBone("Center");
		var alternate = unit.StateBoneModeChange = mode.skeleton.FindBone("Head");
		head.UpdateWorldTransform(2, 3, 90, 1, 1, 0, 0);
		center.UpdateWorldTransform(3, 4, 0, 1, 1, 0, 0);
		alternate.UpdateWorldTransform(4, 5, 90, 1, 1, 0, 0);
		var part = new Part { Owner = unit, Position = new(12, 8, 3) };
		static bool Match(Vector3 v, float x, float y, float z) => v.x == x && v.y == y && v.z == z;
		SceneScripting.Initialize(nodes);
		try
		{
			PreparedTransformInputs.Initialize(poses);
			RuntimeBinding.Set(typeof(SkillEffectCtrl), "staticBattleManager", manager);
			PreparedEffectInputs.Bind(effect, 0.25f);
			effect.SetSortOrderBack();
			check(!effect.IsFront && effect.PostCalls == 1, "Back sorting must dispatch its post-process even without renderers.");
			var normal = new SkillEffectBase { EffectTarget = eEffectTarget.ALL_TARGET, TargetBone = eTargetBone.BOTTOM, TrackType = eTrackType.NONE };
			effect.SetPossitionAppearanceType(normal, part, unit, null!);
			check(Match(current.position, 14, 14, 14), "A normal effect lost its prefab position offset.");
			var action = normal.TargetAction = Shell<ActionParameter>();
			action.TargetList = [new Part { Position = new(-10, 0, 0) }, new Part { Position = new(2, 0, 0) }, new Part { Position = new(44, 0, 0) }];
			normal.EffectTarget = eEffectTarget.TARGET_CENTER_FOR_FIREARM;
			foreach (var (limit, mid) in new[] { (2, -4), (0, 17), (-1, -10) })
			{
				action.TargetNum = limit;
				normal.TrackType = eTrackType.BONE;
				effect.SetPossitionAppearanceType(normal, part, unit, null!);
				check(Match(current.position, mid, 8, 0) && normal.TrackType == eTrackType.NONE, "Target-list midpoint or limit changed.");
			}
			var xOnly = effect.TrackTarget(part, new(1, 2, 3), true, false);
			check(xOnly.MoveNext() && Match(current.position, 13, 8, 0), "X-only tracking changed another axis.");
			var yOnly = effect.TrackTarget(part, new(2, 4, 5), false, true);
			check(yOnly.MoveNext() && Match(current.position, 13, 12, 0) && !xOnly.MoveNext(), "Replacement tracking failed to cancel the old routine.");
			var follow = effect.TrackTarget(part, default, true, true, head, true, SkillEffectCtrl.eToadTrackType.HEAD);
			check(follow.MoveNext() && Match(current.position, 4, 9, 0) && current.localRotation.z > 0.7f, "Head tracking used the wrong pose.");
			unit.MotionPrefix = 1;
			check(follow.MoveNext() && Match(current.position, -4, 10, 0) && current.localRotation.z < -0.7f, "Mode change lost the alternate head or the mirrored rotation.");
			unit.MotionPrefix = -1;
			check(follow.MoveNext() && Match(current.position, 4, 9, 0), "Mode change back retained an obsolete bone.");
			var scaled = effect.TrackTarget(spine, new(1, 2, 3), _traskScale: mode.transform, _coefficient: 0.5f);
			check(scaled.MoveNext() && Match(current.position, 5, 8, 11) && Match(current.localScale, -1, 5, 2), "Skeleton tracking lost its offset or scale.");
			check(scaled.MoveNext() && Match(current.localScale, -1, 5, 2), "Tracked scale compounded each frame.");
			effect.SortTarget = unit;
			RuntimeBinding.Set(effect, "boneTimeLine", new List<SkillEffectCtrl.BoneTimeLineData> { new() { BoneName = "Head", Time = 0.25f }, new() { BoneName = "Center", Time = 0.5f } });
			var timeline = (IEnumerator)RuntimeBinding.Call(effect, "updateBoneTimeLine", part, false)!;
			RuntimeBinding.Set(effect, "isPause", true);
			check(timeline.MoveNext() && timeline.MoveNext() && Match(current.position, 4, 9, 0), "Paused bone timeline advanced.");
			RuntimeBinding.Set(effect, "isPause", false);
			check(timeline.MoveNext() && Match(current.position, 4, 9, 0) && timeline.MoveNext() && Match(current.position, 6, 12, 0), "Bone switch happened on the wrong frame.");
			effect.Target = unit;
			state.IsDead = true;
			int calls = 0;
			effect.OnEffectEnd = _ => calls++;
			var timer = (IEnumerator)RuntimeBinding.Call(effect, "updateTimer", 0)!;
			RuntimeBinding.Set(effect, "isPause", true);
			check(timer.MoveNext() && timer.MoveNext() && calls == 0, "A paused effect advanced its timer.");
			RuntimeBinding.Set(effect, "isPause", false);
			check(!timer.MoveNext() && calls == 2, "Target death and timeout have independent callbacks on the same frame.");
			check(!follow.MoveNext() && !scaled.MoveNext() && !timeline.MoveNext(), "A finished effect continued to follow its target.");
		}
		finally
		{
			PreparedEffectInputs.Release(effect);
			RuntimeBinding.Set(typeof(SkillEffectCtrl), "staticBattleManager", previous);
			PreparedTransformInputs.EndSession();
			SceneScripting.EndSession();
		}
	}
}
