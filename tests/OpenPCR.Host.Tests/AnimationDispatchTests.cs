using global::Elements;
using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Reflection;
using OpenPCR;

internal static class AnimationDispatchTests
{
	internal static void Run(Action<bool, string> check)
	{
		var data = new SkeletonData();
		((ExposedList<BoneData>)typeof(SkeletonData).GetField("bones", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(data)!).Add(new BoneData(0, "root", null!));
		var timeline = new TranslateTimeline(1, 0);
		timeline.SetFrame(0, 0f, 2f, 3f);
		((Dictionary<string, Animation>)typeof(SkeletonData).GetField("animations", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(data)!).Add("move", new Animation("move", new ExposedList<Timeline> { timeline }, 1f));
		BattleAnimKitController controller = (BattleAnimKitController)RuntimeHelpers.GetUninitializedObject(typeof(BattleAnimKitController));
		controller.skeleton = new Skeleton(data);
		controller.state = new AnimationState(new AnimationStateData(data));
		controller.valid = true;
		controller.timeScale = 1f;
		controller.AnimationName = "move";
		var entry = controller.state.GetCurrent(0);
		var bone = controller.skeleton.FindBone("root");
		check(entry.time == 0f && bone.WorldY == 0f, "AnimationName dispatched to inherited Update and advanced the battle pose.");
		((global::OpenPCR.AnimKit.Scene.SkeletonAnimation)controller).Update();
		((global::OpenPCR.AnimKit.Scene.SkeletonRenderer)controller).LateUpdate();
		check(entry.time == 0f && bone.WorldY == 0f, "Automatic virtual Update/LateUpdate bypassed Native empty overrides.");
		controller.Update(0.25f);
		check(entry.time == 0.25f && bone.WorldY == 3f, "Native empty Update suppressed the explicit battle animation driver.");
		CheckLightMixing(check);
	}

	// Zero frames catch accidental calls to the nonvirtual AttachmentTimeline.Apply instead of Timeline.Apply.
	private sealed class AttachmentProbe(Action<float, float, MixDirection> record) : AttachmentTimeline(0, 0), Timeline
	{
		void Timeline.Apply(Skeleton skeleton, float lastTime, float time, ExposedList<Event> events, float alpha, MixPose pose, MixDirection direction)
		{
			if (events != null || pose != MixPose.Setup || alpha != (direction == MixDirection.In ? 1f : 0f))
				throw new InvalidOperationException("Unexpected light attachment arguments.");
			record(lastTime, time, direction);
		}
	}

	private static void CheckLightMixing(Action<bool, string> check)
	{
		var data = new SkeletonData();
		var skeleton = new Skeleton(data);
		var state = new AnimationState(new AnimationStateData(data));
		var order = new List<string>();
		var times = new List<(float Last, float Time)>();
		Animation Clip(string name)
		{
			var attachment = new AttachmentProbe((last, time, direction) =>
			{
				order.Add(name + direction);
				times.Add((last, time));
			});
			return new Animation(name, new ExposedList<Timeline> { attachment }, 1f);
		}
		var a = Clip("a"); var b = Clip("b"); var c = Clip("c");
		state.Data.SetMix(a, b, 1f);
		state.Data.SetMix(b, c, 1f);
		state.Complete += entry => order.Add(entry.Animation.Name + "Complete");
		check(!state.LightApply(skeleton, true), "An empty animation state reported an active track.");
		bool rejected = false;
		try { state.LightApply(null!, false); }
		catch (ArgumentNullException e) when (e.ParamName == "skeleton") { rejected = true; }
		check(rejected, "LightApply must reject a null skeleton even without visual updates.");

		var first = state.SetAnimation(1, a, false);
		RuntimeBinding.Set(first, "delay", 0.125f);
		check(!state.LightApply(skeleton, true) && order.Count == 0, "An empty or delayed track must not apply.");
		state.Update(0.25f);
		check(state.LightApply(skeleton, false) && order.Count == 0, "A nonvisual update applied attachments.");
		var second = state.SetAnimation(1, b, false);
		state.Update(0.125f);
		state.LightApply(skeleton, true);
		check(string.Join(",", order) == "aOut,bIn" && times[0] == (0.125f, 0.25f) && times[1] == (-1f, 0.125f),
			"The first visual mix lost the previous clock or reversed the tracks.");
		order.Clear(); times.Clear();
		state.SetAnimation(1, c, false);
		state.Update(1f);
		state.LightApply(skeleton, true);
		check(string.Join(",", order) == "aOut,bOut,cIn,aComplete,bComplete,cComplete",
			"Mixed attachments must run oldest first, then the current track, then queued completions.");
		check(times.Count == 3 && times[0] == (0.25f, 1f) && times[1] == (0.125f, 1f) && times[2] == (-1f, 1f),
			"Mixed attachment times must use the previous animation sample and clamp to the end.");
		check((float)RuntimeBinding.Get(first, "nextTrackLast")! == 1.25f && (float)RuntimeBinding.Get(second, "nextTrackLast")! == 1.125f,
			"Outgoing raw track times must advance beyond the clamped animation time.");

		order.Clear();
		var cut = new AnimationState(new AnimationStateData(data));
		cut.Complete += entry => order.Add(entry.Animation.Name + "Complete");
		cut.SetAnimation(0, a, false);
		cut.Update(0.75f);
		cut.LightApply(skeleton, false);
		cut.SetAnimation(0, b, false);
		cut.Update(0.25f);
		cut.LightApply(skeleton, true);
		check(string.Join(",", order) == "aOut,bIn", "A zero-duration mix must reset attachments without completing the outgoing track.");

		order.Clear();
		var skipped = new AnimationState(state.Data);
		skipped.Complete += entry => order.Add(entry.Animation.Name + "Complete");
		var outgoing = skipped.SetAnimation(0, a, false);
		skipped.Update(0.75f);
		skipped.LightApply(skeleton, false);
		skipped.SetAnimation(0, b, false);
		skipped.Update(1f);
		skipped.LightApply(skeleton, false);
		check(string.Join(",", order) == "bComplete" && (float)RuntimeBinding.Get(outgoing, "nextTrackLast")! == 0.75f,
			"A nonvisual update must process only the current track's completion and samples.");
	}
}
