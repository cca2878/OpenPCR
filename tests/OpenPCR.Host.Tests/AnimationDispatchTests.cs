using global::Elements;
using global::OpenPCR.AnimKit;
using global::OpenPCR.AnimKit.Scene;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Reflection;
using OpenPCR;
using OpenPCR.Runtime.Impl;
using Api = OpenPCR.Runtime.Api;
using Audio = OpenPCR.Foundation.Audio;
using UI = OpenPCR.UICompat;
using EventDelegate = OpenPCR.UICompat.EventDelegate;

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
		check(entry.time == 0f && bone.WorldY == 0f, "Automatic update must be gated when CallUpdate is false.");
		controller.Update(0.25f);
		check(entry.time == 0.25f && bone.WorldY == 3f, "The CallUpdate gate suppressed the explicit battle animation driver.");
		CheckLightMixing(check);
		CheckSetupAndEvents(check);
		CheckAnimationResources(check);
		CheckFinishedCallbacks(check);
		CheckStageBackground(check);
		CheckTweens(check);
		CheckWidgetCallbacks(check);
		CheckResourceState(check);
	}

	private static void CheckWidgetCallbacks(Action<bool, string> check)
	{
		var first = new UI.UIButton();
		var second = new UI.UIButton();
		var receiver = new CallbackReceiver();
		var collider = new Api.Collider2D();
		var slider = new UI.UISlider { numberOfSteps = 5 };
		var texture = new UI.UITexture { type = UI.UIBasicSprite.Type.Filled, fillDirection = UI.UIBasicSprite.FillDirection.Horizontal };
		var enabled = new Dictionary<object, bool>(ReferenceEqualityComparer.Instance);
		int handle = 0;
		EngineSceneNode Node(params Api.Behaviour[] items)
		{
			var owner = RuntimeHelpers.GetUninitializedObject(typeof(Api.GameObject));
			var transform = Activator.CreateInstance(typeof(Api.Transform), true)!;
			var components = new List<EngineSceneObject> { new(transform, (IntPtr)(++handle)) };
			var registrations = new List<EngineBehaviourRegistration>();
			foreach (var item in items)
			{
				components.Add(new(item, (IntPtr)(++handle)));
				registrations.Add(new(item, true));
				enabled.Add(item, true);
			}
			return new(new(owner, (IntPtr)(++handle)), components, null, new(owner, true, false, byte.MaxValue, registrations));
		}
		SceneScripting.Initialize([Node(first, second, collider, receiver), Node(slider, texture)]);
		try
		{
			var publisher = new OpenPCR.Host.SceneActivityPublisher(enabled);
			PreparedSceneOperations.Initialize(_ => throw new InvalidOperationException(), publisher.Publish,
				getEnabled: item => enabled[item], setEnabled: (item, value) =>
				{
					enabled[item] = value;
					publisher.Publish(SceneScripting.GameObject(item), true);
				});
			first.SetOnClickDelegate(receiver, receiver.Increment);
			EventDelegate.Execute((List<EventDelegate>)RuntimeBinding.Get(first, "onClick")!);
			check(receiver.Value == 1 && first.duration == 0.2f, "The button callback target or hover duration differs.");
			first.isEnabled = false;
			check(!collider.enabled && !first.isEnabled && (UI.UIButtonColor.State)RuntimeBinding.Get(second, "mState")! == UI.UIButtonColor.State.Disabled,
				"Disabling the collider must notify every button on its owner.");
			first.isEnabled = true;
			check(collider.enabled && first.isEnabled && (UI.UIButtonColor.State)RuntimeBinding.Get(second, "mState")! == UI.UIButtonColor.State.Normal,
				"Re-enabling the collider did not restore the normal button state.");

			slider.foregroundWidget = texture;
			int changed = 0;
			bool updatedFirst = false;
			EventDelegate.Add(slider.onChange, () =>
			{
				changed++;
				updatedFirst = ReferenceEquals(UI.UIProgressBar.current, slider) && texture.fillAmount == slider.value;
			}, false);
			slider.value = 0.9f;
			check(changed == 0 && slider.value == 1f, "Changing only the raw value must not raise a stepped callback.");
			slider.value = 0.625f;
			check(changed == 1 && slider.value == 0.5f && updatedFirst && UI.UIProgressBar.current is null,
				"Half-step rounding or callback order differs from the progress control.");
			texture.type = UI.UIBasicSprite.Type.Simple;
			slider.value = 0f;
			check(!texture.enabled && texture.drawRegion.z == 0f && changed == 2, "Empty progress must hide a cropped foreground.");
			slider.value = 0.75f;
			check(texture.enabled && texture.drawRegion.z == 0.75f && changed == 3, "Nonempty progress must restore the foreground.");
		}
		finally
		{
			PreparedSceneOperations.EndSession();
			SceneScripting.EndSession();
		}

		var panel = new UI.UIPanel();
		var draw = new UI.UIDrawCall();
		panel.drawCalls.Add(draw);
		panel.alpha = -1f;
		check(panel.alpha == 0f && draw.isDirty && panel.worldToLocal.m33 == 1f, "Panel opacity must clamp and invalidate existing draw calls.");
		var root = new UI.UIRoot();
		check(root.fitHeight && root.manualWidth == 1280 && root.manualHeight == 720 && new UI.UIGrid().cellWidth == 200f &&
			new UI.UILabel().keepCrispWhenShrunk == UI.UILabel.Crispness.OnDesktop, "UI construction defaults differ.");
	}

	private static void CheckTweens(Action<bool, string> check)
	{
		var texture = new UI.UITexture();
		var alpha = new UI.TweenAlpha { from = 0f, to = 1f };
		var turn = new UI.TweenRotation { from = default, to = new Api.Vector3(0f, 0f, 270f) };
		var position = new UI.TweenPosition { from = new Api.Vector3(2f, 4f), to = new Api.Vector3(6f, 12f) };
		var owner = RuntimeHelpers.GetUninitializedObject(typeof(Api.GameObject));
		var transform = Activator.CreateInstance(typeof(Api.Transform), true)!;
		bool enabled = true;
		EngineSceneActivity Activity() => new(owner, true, false, byte.MaxValue,
			[new(texture, true), new(alpha, enabled), new(turn, true), new(position, true)]);
		SceneScripting.Initialize([new(new(owner, (IntPtr)1),
			[new(transform, (IntPtr)2), new(texture, (IntPtr)3), new(alpha, (IntPtr)4), new(turn, (IntPtr)5), new(position, (IntPtr)6)], null, Activity())]);
		try
		{
			PreparedTransformInputs.Initialize([new(transform, default, new(1, 1, 1), new(0, 0, 0, 1))]);
			PreparedSceneOperations.Initialize(_ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(),
				getEnabled: item => !ReferenceEquals(item, alpha) || enabled,
				setEnabled: (item, value) =>
				{
					if (!ReferenceEquals(item, alpha)) throw new InvalidOperationException();
					enabled = value;
					SceneScripting.PublishActivity([Activity()]);
				});
			ScriptingTime.Initialize(new(default, new(1, 8, 1), default, new(1, 2, 1), 7), 1f);
			OpenPCR.Foundation.OverrideApplication.targetFrameRate = 120;
			int finished = 0;
			bool disabledBeforeCallback = false;
			alpha.SetOnFinished(() => { finished++; disabledBeforeCallback = !alpha.enabled && !alpha.isActiveAndEnabled; });
			alpha.PlayForward();
			check(texture.alpha == 0.5f && enabled && finished == 0, "Alpha tween must use the prepared unscaled clock.");
			RuntimeBinding.Call(alpha, "Update");
			check(texture.alpha == 1f && enabled && finished == 0, "An exact endpoint should remain active until crossed.");
			RuntimeBinding.Call(alpha, "Update");
			check(disabledBeforeCallback && finished == 1 && !enabled && alpha.onFinished.Count == 1, "Tween must disable before dispatch and retain repeat callbacks.");
			OpenPCR.Foundation.OverrideApplication.targetFrameRate = 30;
			alpha.ResetToBeginning();
			alpha.ignoreTimeScale = false;
			alpha.PlayForward();
			check(texture.alpha == 0.125f && OpenPCR.Foundation.OverrideApplication.targetFrameRate == 30, "A display-rate request changed the scaled tween clock.");
			RuntimeBinding.Call(position, "Awake");
			position.Sample(0.25f, false);
			check(position.value.Equals(new Api.Vector3(3f, 6f, 0f)), "Tween position must use the local transform on an unanchored widget.");
			turn.Sample(0.5f, false);
			check(MathF.Abs(turn.value.eulerAngles.z - 135f) < 0.001f, "Euler tween chose a quaternion shortcut.");
			turn.quaternionLerp = true;
			turn.Sample(0.5f, false);
			check(MathF.Abs(turn.value.eulerAngles.z - 315f) < 0.001f, "Quaternion tween did not follow the shorter arc.");
		}
		finally
		{
			ScriptingTime.EndSession();
			PreparedSceneOperations.EndSession();
			PreparedTransformInputs.EndSession();
			SceneScripting.EndSession();
		}
	}

	private static void CheckStageBackground(Action<bool, string> check)
	{
		var texture = new UI.UITexture();
		check(texture.width == 100 && texture.alpha == 1f && texture.color.Equals(Api.Color.white) && !texture.isAnchored &&
			texture.topAnchor.relative == 1f && texture.rightAnchor.relative == 1f && texture.material is null && texture.mainTexture is null,
			"Initial stage background dimensions, color or anchor state differ.");
		check(texture.fillGeometry && texture.geometry.verts.size == 0 && texture.geometry.uvs.size == 0 && texture.geometry.cols.size == 0 &&
			((Api.Rect)RuntimeBinding.Get(texture, "mRect")!).Equals(new Api.Rect(0f, 0f, 1f, 1f)),
			"Texture geometry must be empty and use a full unit rectangle.");
		texture.border = new Api.Vector4 { x = 2f, z = 3f };
		texture.type = UI.UIBasicSprite.Type.Sliced;
		texture.width = 1;
		check(texture.width == 6 && texture.aspectRatio == 0.06f, "Sliced width must include horizontal borders and round up to even pixels.");
		texture.alpha = 0.25f;
		check(texture.color.a == 0.25f && texture.alpha == 0.25f, "Stage background alpha did not persist.");
		var owner = RuntimeHelpers.GetUninitializedObject(typeof(Api.GameObject));
		var transform = Activator.CreateInstance(typeof(Api.Transform), true)!;
		SceneScripting.Initialize([new(new(owner, (IntPtr)1), [new(transform, (IntPtr)2), new(texture, (IntPtr)3)], null,
			new(owner, true, false, byte.MaxValue, [new(texture, true)]))]);
		try
		{
			PreparedTransformInputs.Initialize([new(transform, default, new(1f, 1f, 1f), new(0f, 0f, 0f, 1f))]);
			texture.transform.localScale = new Api.Vector3(1.5f, 1.25f, 1f);
			check(ReferenceEquals(texture.cachedTransform, transform) && PreparedTransformInputs.LocalScale(transform).Equals(new EngineVector(1.5f, 1.25f, 1f)),
				"Stage scale must be visible through the same prepared transform used for the background.");
		}
		finally
		{
			PreparedTransformInputs.EndSession();
			SceneScripting.EndSession();
		}
	}

	private static void CheckResourceState(Action<bool, string> check)
	{
		var error = Audio.AudioPlayback.Error(Audio.SoundGroup.Voice);
		check(error.IsError && error.SoundGroup == Audio.SoundGroup.Voice && error.AtomSourceListIndex == -1 && error.CueId == -1 &&
			error.CueName == string.Empty && error.CueSheetName == string.Empty && !error.Is3dSound && error.PlaybackId == 0,
			"Failed playback must keep the caller's group and empty cue identity.");
		var playback = new Audio.AudioPlayback(new(17), false, Audio.SoundGroup.Se, true, 3, "sheet", "cue", 12);
		check(playback.PlaybackId == 17 && !playback.IsError && playback.Is3dSound && playback.CueId == 12,
			"The playback descriptor must retain its supplied identifier without opening a device.");

		var manager = new OpenPCR.Foundation.AssetManager();
		var texture = new UI.UITexture();
		RuntimeBinding.Set(texture, "m_CachedPtr", new IntPtr(1));
		manager.SetAssetBundle("synthetic", null!);
		manager.SetObjectList("synthetic", [new("ui/background.prefab", texture)]);
		check(manager.HasObjectList("synthetic") && ReferenceEquals(manager.LoadObject("BACKGROUND", typeof(UI.UIWidget)), texture) &&
			manager.LoadObject("back", typeof(UI.UITexture)) is null && manager.LoadObject("background", typeof(UI.UIButton)) is null,
			"Object lookup must require a complete filename stem and the requested type or a subclass.");
	}

	private sealed class CallbackReceiver : OpenPCR.Runtime.Api.MonoBehaviour
	{
		public int Value;
		public void Increment() => Value++;
		public void Double(int input, out int output) => output = Value = input * 2;
	}

	private static void CheckFinishedCallbacks(Action<bool, string> check)
	{
		var unbound = new EventDelegate.Parameter();
		check(unbound.type == typeof(void) && unbound.expectedType == typeof(void) && unbound.value is null, "Unbound callback parameter must default to void.");
		var receiver = new CallbackReceiver();
		RuntimeBinding.Set(receiver, "m_CachedPtr", new IntPtr(1));
		var bound = new EventDelegate(receiver, nameof(CallbackReceiver.Double));
		check(bound.parameters[0].expectedType == typeof(int) && bound.parameters[1].expectedType == typeof(int).MakeByRefType(),
			"Callback binding must record the target argument types.");
		bound.parameters[0].value = 7;
		var calls = new List<EventDelegate>();
		EventDelegate.Add(calls, bound, true);
		check(!ReferenceEquals(calls[0].parameters, bound.parameters) && ReferenceEquals(calls[0].parameters[1], bound.parameters[1]) &&
			bound.GetHashCode() == "EventDelegate".GetHashCode(), "Adding a method callback must copy the array and preserve parameter identity.");
		EventDelegate.Execute(calls);
		check(calls.Count == 0 && receiver.Value == 14 && (int)bound.parameters[1].value == 14, "One-shot callback did not write through its output parameter.");
		var order = new List<int>();
		EventDelegate.Callback replace = () =>
		{
			order.Add(1);
			EventDelegate.Set(calls, () => order.Add(2));
		};
		var first = EventDelegate.Add(calls, replace, true);
		check(ReferenceEquals(first, EventDelegate.Add(calls, replace, false)) && first.oneShot && calls.Count == 1,
			"Registering the same callback twice changed its one-shot state.");
		EventDelegate.Execute(calls);
		check(order.Count == 2 && order[0] == 1 && order[1] == 2 && calls.Count == 1, "Replacement callback must run at the same index.");
		var boundary = new OutOfBoundaryException("synthetic callback");
		EventDelegate.Set(calls, () => throw boundary);
		bool observed = false;
		try
		{
			EventDelegate.Execute(calls);
		}
		catch (OutOfBoundaryException error) when (ReferenceEquals(error, boundary))
		{
			observed = true;
		}
		check(observed, "Callback dispatch swallowed an unsupported operation.");
	}

	private static void CheckAnimationResources(Action<bool, string> check)
	{
		const int unit = 101001;
		const int enemy = 1000001;
		var table = AnimKitConverterDefine.DataDic;
		var banner = table[eAnimKitCharacterAnimeId.MINI_BANNER];
		var cinema = table[eAnimKitCharacterAnimeId.CINEMA];
		check(table.Count == 276 && banner.AnimeName == "mini_banner" && cinema.AnimeName == "_cinema_battle_unit_" &&
			banner.SpineConvertCategoryType == eAnimKitConvertCategoryType.NORMAL && cinema.SpineConvertCategoryType == eAnimKitConvertCategoryType.NORMAL,
			"Character animation resource metadata differs from the target.");
		var convert = (AnimKitConverterDefine.CONVERT_FUNC)RuntimeBinding.Get(banner, "animationCheck")!;
		convert(out var binary, out var index, unit, "12_mini_banner", banner.AnimeName, null!);
		check(binary == eAnimKitBinaryAnimationId.COMMON_BATTLE && index == 12, "Two-digit banner motion should select the shared battle resource.");
		convert(out binary, out index, enemy, "12_mini_banner", banner.AnimeName, null!);
		check(binary == eAnimKitBinaryAnimationId.BATTLE && index == enemy, "Enemy banner motion should keep its atlas identity.");
		convert = (AnimKitConverterDefine.CONVERT_FUNC)RuntimeBinding.Get(cinema, "animationCheck")!;
		convert(out binary, out index, unit, "102001_cinema_battle_unit_1", cinema.AnimeName, null!);
		check(binary == eAnimKitBinaryAnimationId.CINEMA_BATTLE && index == 102001, "Cinema motion should select the six-digit animation unit.");
		convert(out binary, out index, unit, "12_cinema_battle_unit_1", cinema.AnimeName, null!);
		check(binary == eAnimKitBinaryAnimationId.CINEMA_BATTLE && index == 0, "A two-digit motion must not be used as a cinema unit.");
		convert(out binary, out index, unit, "101001_attack", cinema.AnimeName, null!);
		check(binary == eAnimKitBinaryAnimationId.NONE && index == -1, "A non-matching animation should reset both outputs.");
		static int Select(eAnimKitBinaryAnimationId id, int motion, int atlas = unit) =>
			AnimKitManager.SelectResourceIndexFromUnitIdWeaponId(id, atlas, motion);
		check(Select(eAnimKitBinaryAnimationId.CINEMA_BATTLE, 0) == unit && Select(eAnimKitBinaryAnimationId.CINEMA_BATTLE, 7) == 0 &&
			Select(eAnimKitBinaryAnimationId.CINEMA_ROOM, 7) == unit && Select(eAnimKitBinaryAnimationId.LABYRINTH_EVENT_DRAMA_BATTLE_UNIT, 7) == unit,
			"Cinema and labyrinth animation resource indexes must use their own motion rules.");
		check(Select(eAnimKitBinaryAnimationId.FPC, 7) == 7 && Select(eAnimKitBinaryAnimationId.TOPIC_TALK, 0) == unit &&
			Select(eAnimKitBinaryAnimationId.COMMON_BATTLE, 0, enemy) == -1 && Select(eAnimKitBinaryAnimationId.LOADING, 7, 900000) == 900000 &&
			Select(eAnimKitBinaryAnimationId.NONE, 7) == -1, "Common, loading or unavailable animation index selection differs from the target.");

		var manager = new AnimKitManager();
		var names = RuntimeBinding.Get(manager, "animationNameDictionary")!;
		var keys = (long[])RuntimeBinding.Get(names, "keyArray")!;
		var values = (List<string>[])RuntimeBinding.Get(names, "valueArray")!;
		check(keys.Length == 64 && values.Length == 64, "Animation name storage must start with 64 keys and values.");
		RuntimeBinding.Set(names, "count", 1);
		keys[^1] = 9;
		values[^1] = ["last"];
		RuntimeBinding.Call(manager, "onInit");
		check((int)RuntimeBinding.Get(names, "count")! == 0 && keys[^1] == 0 && values[^1] is null &&
			ReferenceEquals(names, RuntimeBinding.Get(manager, "animationNameDictionary")), "Animation initialization must clear the entire backing arrays in place.");
	}

	private static void CheckSetupAndEvents(Action<bool, string> check)
	{
		var regions = new List<AtlasRegion> { new() { name = "one" }, new() { name = "two" } };
		var atlas = new Atlas([new AtlasPage()], regions);
		using var it = atlas.GetEnumerator();
		check(it.MoveNext() && ReferenceEquals(it.Current, regions[0]) && it.MoveNext() && ReferenceEquals(it.Current, regions[1]) && !it.MoveNext(),
			"Atlas enumeration must return regions in source order.");
		var setup = new Skin("skin");
		var attachment = new AtlasAttachmentLoader(atlas).NewRegionAttachment(setup, "icon", "one");
		var key = new Skin.AttachmentKeyTuple(7, "icon");
		setup.AddAttachment(7, "icon", attachment);
		var copy = setup.CopyAttachment();
		check(!ReferenceEquals(copy, setup.Attachments) && ReferenceEquals(copy.Comparer, setup.Attachments.Comparer) &&
			copy.Comparer.GetHashCode(key) == unchecked("icon".GetHashCode() + 37 * 7) && ReferenceEquals(copy[key], attachment),
			"Copied skins must retain the Native slot/name comparer and share attachments.");
		var parent = new MeshAttachment("parent") { Edges = [1, 2], WorldVerticesLength = 8, HullLength = 4, Width = 5, Height = 6 };
		var child = new MeshAttachment("child") { ParentMesh = parent };
		check(ReferenceEquals(child.ParentMesh, parent) && ReferenceEquals(child.Edges, parent.Edges) && child.WorldVerticesLength == 8 &&
			child.HullLength == 4 && child.Width == 5 && child.Height == 6 && !child.ApplyDeform(parent) && child.ApplyDeform(child),
			"Linked mesh setup must copy geometry by reference without enabling inherited deform.");
		RuntimeBinding.Set(child, "inheritDeform", true);
		check(child.ApplyDeform(parent), "Linked mesh must accept deformation from its parent when enabled.");
		child.ParentMesh = null!;
		check(!child.ApplyDeform(parent) && ReferenceEquals(child.Edges, parent.Edges), "Unlinking must keep the copied geometry.");
		var mesh = new MeshGenerator();
		check(mesh.settings.useClipping && mesh.settings.pmaVertexColors && mesh.settings.zSpacing == 0f && !mesh.settings.immutableTriangles,
			"Mesh setup settings differ from the Native defaults.");
		var source = new SkeletonRendererInstruction { rawVertexCount = 19, immutableTriangles = true, hasActiveClipping = true };
		source.attachments.Add(attachment);
		source.submeshInstructions.Add(new SubmeshInstruction());
		var target = new SkeletonRendererInstruction();
		target.Set(source);
		check(target.rawVertexCount == 19 && target.immutableTriangles && target.hasActiveClipping &&
			target.submeshInstructions.Count == 1 && target.attachments.Count == 1 && ReferenceEquals(target.attachments.Items[0], attachment) &&
			!ReferenceEquals(source.attachments.Items, target.attachments.Items), "Rendering instruction copies lost flags or share writable arrays.");

		var timeline = new EventTimeline(3);
		timeline.SetFrame(0, new Event(0.25f, new EventData("a")));
		timeline.SetFrame(1, new Event(0.25f, new EventData("b")));
		timeline.SetFrame(2, new Event(0.75f, new EventData("c")));
		var fired = new ExposedList<Event>();
		timeline.Apply(null!, 0.5f, 0.25f, fired, 1, MixPose.Setup, MixDirection.In);
		check(fired.Count == 3 && fired.Items[0].Data.Name == "c" && fired.Items[1].Data.Name == "a" && fired.Items[2].Data.Name == "b",
			"Event wrap must queue the previous tail before simultaneous events in the next cycle.");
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
