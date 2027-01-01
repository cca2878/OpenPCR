using System;
using System.Collections;
using System.IO;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle;
using Elements.Data;
using Google.Protobuf;
using K4os.Compression.LZ4;
using Microsoft.Data.Sqlite;
using OpenPCR;
using OpenPCR.AnimKit;
using OpenPCR.Checkpoint;
using OpenPCR.Host;
using OpenPCR.Runtime.Impl;
using Pcr.Prefab;
using GameObject = OpenPCR.Runtime.Api.GameObject;
using Transform = OpenPCR.Runtime.Api.Transform;

internal static class AnimationPoseTests
{
	private const string Version = "200001010000";
	private const int Guest = 900101;

	internal static void Run(Action<bool, string> check)
	{
		string root = Directory.CreateTempSubdirectory("openpcr-pose-").FullName;
		try
		{
			WriteResources(root);
			using var db = new ResourceDatabases(root, Version);
			using var master = new RuntimeMasterData(db);
			RuntimeBinding.Set(master.Manager, "masterUnitData", new MasterUnitData(null!));
			var inputs = new AnimKitInputs(db, BattlePrefabs.ForPrefabs(db.Prefab, [Guest]));
			CheckPose(inputs.CreateUnitSkin(Guest, master, eAnimKitType.SD_NORMAL), check);
			CheckPose(inputs.CreateMode(Guest, master, eAnimKitType.SD_MODE_CHANGE), check);
			CheckSampling(() => inputs.CreateUnitSkin(Guest, master, eAnimKitType.SD_NORMAL), check);
			CheckRealUpdate(inputs.CreateUnitSkin(Guest, master, eAnimKitType.SD_NORMAL), check);

			// Another battle can need a different subset of exactly the same setup and animation.
			var other = new AnimKitInputs(db, BattlePrefabs.ForPrefabs(db.Prefab, [Guest + 1]));
			var controller = other.CreateUnitSkin(Guest, master, eAnimKitType.SD_NORMAL);
			controller.AnimationName = "move";
			controller.Update(0.25f);
			check(controller.skeleton.FindBone("Wing").WorldY == 8f, "The second battle did not load its own pose.");
			var vertices = new float[2];
			var weighted = (PathAttachment)controller.skeleton.GetAttachment(0, "weighted");
			var route = controller.skeleton.FindSlot("Route");
			route.Attachment = weighted;
			weighted.ComputeWorldVertices(route, 0, 2, vertices, 0);
			check(vertices[1] == 10f, "A retained weighted vertex did not follow its bone.");
			Reject(() => controller.skeleton.FindBone("Tip"), "Tip", check);
			Reject(() => inputs.CreateUnitSkin(Guest, master, eAnimKitType.SD_NORMAL).skeleton.FindBone("Wing"), "Wing", check);
		}
		finally { Directory.Delete(root, true); }
	}

	// The same delta reaches three different Native dispatch paths: full, visual light, and skipped.
	private static void CheckSampling(Func<BattleAnimKitController> create, Action<bool, string> check)
	{
		var full = create();
		var light = create();
		var skipped = create();
		string callbacks = "";
		foreach (var unit in new[] { full, light, skipped })
		{
			unit.AnimationName = "move";
			unit.UpdateLocal += _ => callbacks += "L";
			unit.UpdateWorld += _ => callbacks += "W";
			unit.UpdateComplete += _ => callbacks += "C";
		}
		static float Y(BattleAnimKitController unit) => unit.skeleton.FindBone("Tip").WorldY;
		static Slot PathSlot(BattleAnimKitController unit) => unit.skeleton.FindSlot("Route");
		static float TrackTime(BattleAnimKitController unit) => unit.AnimationState.GetCurrent(0).time;

		full.Update(0.25f);
		light.LightUpdate(0.25f, true);
		skipped.LightUpdate(0.25f, false);
		check(TrackTime(full) == 0.25f && TrackTime(light) == TrackTime(full) && TrackTime(skipped) == TrackTime(full),
			"Light and full updates must advance the same track clock.");
		check(callbacks == "LWC" && Y(full) == 4f && Y(light) == 0f && Y(skipped) == 0f,
			"Light updates must preserve the last world pose and omit bone callbacks.");
		check(PathSlot(full).Attachment.Name == "end" && PathSlot(light).Attachment.Name == "end" && PathSlot(skipped).Attachment.Name == "start",
			"Visual light frames must dispatch retained attachment keys. Skipped frames must not.");
		callbacks = "";
		foreach (var unit in new[] { full, light, skipped }) unit.Update(0.25f);
		check(callbacks == "LWCLWCLWC" && Y(light) == Y(full) && Y(skipped) == Y(full) && Y(full) == 4f,
			"The next full update did not sample the retained bone for every controller.");
		check(PathSlot(full).AttachmentTime == 0.25f && PathSlot(light).AttachmentTime == 0.25f &&
			PathSlot(skipped).AttachmentTime == 0f && PathSlot(skipped).Attachment.Name == "end",
			"Skipping must defer the actual attachment change and its timestamp to the next full frame.");
	}

	private sealed class BattleClock : IBattleManagerForBattleAnimKitController
	{
		public bool Skipping = true;
		public float DeltaTime => 0.5f;
		public bool IsSkipping() => Skipping;
		public bool IsPausingEffectSkippedInThisFrame => throw new NotSupportedException();
		public void AddUnitSpineControllerList(BattleAnimKitController controller) => throw new NotSupportedException();
		public void RemoveUnitSpineControllerList(BattleAnimKitController controller) => throw new NotSupportedException();
		public void AppendCoroutine(IEnumerator cr, ePauseType pauseType, UnitCtrl unit) => throw new NotSupportedException();
	}

	private static void CheckRealUpdate(BattleAnimKitController controller, Action<bool, string> check)
	{
		var clock = new BattleClock();
		var previous = RuntimeBinding.Get(typeof(BattleAnimKitController), "staticBattleManager");
		var owner = RuntimeHelpers.GetUninitializedObject(typeof(GameObject));
		var transform = Activator.CreateInstance(typeof(Transform), true)!;
		EngineSceneActivity Activity(bool enabled) => new(owner, true, false, byte.MaxValue, [new(controller, enabled)]);
		SceneScripting.Initialize([new(new(owner, (IntPtr)1), [new(transform, (IntPtr)2), new(controller, (IntPtr)3)], null, Activity(false))]);
		try
		{
			ScriptingTime.Initialize(new(default, new(1, 4, 1), default, default, 1), 2f);
			RuntimeBinding.Set(typeof(BattleAnimKitController), "staticBattleManager", clock);
			controller.IsConstantVelocity = true;
			controller.timeScale = 0.5f;
			controller.AnimationName = "move";
			var track = controller.state.GetCurrent(0);
			var bone = controller.skeleton.FindBone("Tip");
			var path = controller.skeleton.FindSlot("Route");
			int complete = 0;
			controller.state.Complete += _ => complete++;
			controller.RealUpdate(true);
			SceneScripting.PublishActivity([Activity(true)]);
			controller.valid = false;
			controller.RealUpdate(true);
			check(track.time == 0f && path.AttachmentTime == 0f, "An inactive or invalid controller advanced.");
			controller.valid = true;
			controller.RealUpdate();
			controller.RealUpdate(true);
			check(track.time == 0.25f && path.AttachmentTime == 0.25f && path.Attachment.Name == "start" && bone.WorldY == 0f,
				"Skipping must advance scaled clocks without applying any pose.");
			clock.Skipping = false;
			controller.RealUpdate(true);
			check(track.time == 0.375f && path.Attachment.Name == "end" && bone.WorldY == 0f, "Light update must only apply attachment keys.");
			Reject(() => _ = controller.skeleton.FindSlot("Decoration").Attachment, "Decoration", check);
			controller.RealUpdate();
			check(track.time == 0.5f && bone.WorldY == 4f, "Default update must apply the whole pose.");
			clock.Skipping = true;
			controller.IsConstantVelocity = false;
			controller.RealUpdate();
			controller.RealUpdate(true);
			controller.RealUpdate(true);
			check(track.time == 1.25f && complete == 1, "A skipped animation must complete exactly once.");
			RuntimeBinding.Set(typeof(BattleAnimKitController), "staticBattleManager", null);
			controller.RealUpdate(true);
			check(track.time == 1.375f, "Detached controllers must still use the host frame delta.");
		}
		finally
		{
			RuntimeBinding.Set(typeof(BattleAnimKitController), "staticBattleManager", previous);
			ScriptingTime.EndSession();
			SceneScripting.EndSession();
		}
	}

	private static void CheckPose(BattleAnimKitController controller, Action<bool, string> check)
	{
		var skeleton = controller.skeleton;
		var slot = skeleton.FindSlot("Decoration");
		var path = skeleton.FindSlot("Route");
		check(skeleton.FindBone("Absent") is null && skeleton.FindSlot("Absent") is null, "Absent names must keep returning null.");
		check(skeleton.FindBone("Center") != null && skeleton.FindBone("State_01") != null && skeleton.FindBone("Parent") != null,
			"Fixed, multipart and ancestor bones must stay available.");
		check(skeleton.FindBone("Guide") != null && path.Attachment.Name == "start", "Path target pose was pruned.");
		var box = (BoundingBoxAttachment)skeleton.GetAttachment(skeleton.FindSlotIndex("Decoration"), "start");
		check(box.Name == "start", "Static skin lookup must still work for setup.");
		Reject(() => skeleton.FindBone("Wing"), "Wing", check);
		Reject(() => _ = slot.Attachment, "Decoration", check);
		Reject(() => _ = slot.AttachmentTime, "Decoration", check);
		Reject(() => box.ComputeWorldVertices(slot, 0, 2, new float[2], 0), "Decoration", check);
		var extraPath = new PathConstraintData("extra");
		RuntimeBinding.Set(extraPath, "target", RuntimeBinding.Get(slot, "data"));
		var pruned = new PathConstraint(extraPath, skeleton);
		Reject(pruned.Update, "Decoration", check);
		Reject(() => RuntimeBinding.Call(skeleton, "SortPathConstraint", pruned), "Decoration", check);
		// A static attachment moved to a retained slot may still refer to a pruned bone by index.
		var weighted = (PathAttachment)skeleton.GetAttachment(0, "weighted");
		var hiddenDeform = new DeformTimeline(1, 0, weighted);
		Reject(() => hiddenDeform.Apply(skeleton, -1, 0, null!, 1f, MixPose.Setup, MixDirection.In), "Decoration", check);
		Reject(() => weighted.ComputeWorldVertices(path, 0, 2, new float[2], 0), "Wing", check);
		var deform = (ExposedList<float>)RuntimeBinding.Get(path, "attachmentVertices")!;
		deform.Add(0f); deform.Add(0f);
		Reject(() => weighted.ComputeWorldVertices(path, 0, 2, new float[2], 0), "Wing", check);
		deform.Clear();

		using var context = new CheckpointContext(CheckpointSharing.IsPreparedReadOnly);
		context.AddRoot("skeleton", skeleton);
		using var initial = context.Capture();
		controller.AnimationName = "move";
		controller.Update(0.25f);
		check(skeleton.FindBone("Tip").WorldY == 4f, "The prefab's named bone did not move.");
		check(path.Attachment.Name == "end" && path.AttachmentTime == 0f, "The path target did not receive its attachment key.");
		check(deform.Count == 2 && deform.Items[0] == 3f && deform.Items[1] == 1f, "The retained path lost its deform vertices.");
		var projected = (ExposedList<Timeline>)RuntimeBinding.Get(controller.state.GetCurrent(0).Animation, "timelines")!;
		check(projected.Items[4] is INoOpTimeline && projected.Items[4].PropertyId == hiddenDeform.PropertyId &&
			projected.Items[5] is DeformTimeline, "Only path targets may sample deformation, and hidden properties must retain their ID.");
		path.AttachmentTime = 0.125f;
		check(path.AttachmentTime == 0.125f, "Kept attachment time did not round-trip.");
		slot.Attachment = null!;
		slot.SetToSetupPose();
		Reject(() => _ = skeleton.Slots.Items[0].Attachment, "Decoration", check);
		context.Restore(initial);
		check(skeleton.FindBone("Tip").WorldY == 0f && path.Attachment.Name == "start" && path.AttachmentTime == 0f,
			"Checkpoint did not restore the retained pose.");
		Reject(() => skeleton.FindBone("Wing"), "Wing", check);
		Reject(() => _ = skeleton.Slots.Items[0].Attachment, "Decoration", check);
	}

	private static void Reject(Action read, string name, Action<bool, string> check)
	{
		try { read(); }
		catch (OutOfBoundaryException e) when (e.Member.Contains(name, StringComparison.Ordinal)) { check(true, name); return; }
		check(false, "Accepted a pruned pose read for " + name);
	}

	private static void WriteResources(string root)
	{
		static SpineBone Bone(string name, int parent) => new() { Name = name, Parent = parent, ScaleX = 1, ScaleY = 1 };
		static SpineAttachment Box(string name) => new() { Key = name, Name = name, Type = SpineAttachmentType.BoundingBox, VertexCount = 1, Vertices = { 2f, 4f } };
		static SpineAttachment Region(string name) => new() { Key = name, Name = name, Type = SpineAttachmentType.Region };
		var weighted = new SpineAttachment
		{
			Key = "weighted",
			Name = "weighted",
			Type = SpineAttachmentType.Path,
			Weighted = true,
			VertexCount = 1,
			Bones = { 1, 5 },
			Vertices = { 2f, 4f, 1f }
		};
		var setup = new SkeletonSetup
		{
			FormatVersion = 1,
			CyspBodyCount = 1,
			Bones = { Bone("root", -1), Bone("Parent", 0), Bone("Center", 1), Bone("State_01", 0), Bone("Tip", 0), Bone("Wing", 0), Bone("Guide", 0) },
			Slots = { new SpineSlot { Name = "Decoration", Bone = 2, AttachmentName = "start" }, new SpineSlot { Name = "Route", Bone = 6, AttachmentName = "start" } },
			Constraints = { new SpineConstraint { Name = "follow", Target = 1, Bones = { 2 }, Path = new SpinePathConstraint() } },
			DefaultSkin = new SpineSkin
			{
				Name = "default",
				Slots =
				{
					new SpineSkinSlot { SlotIndex = 0, Attachments = { Box("start"), Box("end"), weighted } },
					new SpineSkinSlot
					{
						SlotIndex = 1,
						Attachments = { Region("start"), new SpineAttachment { Key = "end", Name = "end", Type = SpineAttachmentType.Path, VertexCount = 1, Vertices = { 2f, 4f } } }
					}
				}
			}
		};
		var animation = new SpineAnimation { FormatVersion = 2, Duration = 1 };
		foreach (int index in new[] { 4, 5 })
		{
			animation.Entries.Add([(int)SpineTimelineKind.Translate, index, 1, (int)SpineTimelineStorage.Pose]);
			animation.PoseFrames.Add([0f, 0f, index == 4 ? 8f : 16f]);
		}
		for (int i = 0; i < 2; i++)
		{
			animation.Entries.Add([(int)SpineTimelineKind.Attachment, i, 1, (int)SpineTimelineStorage.Message]);
			animation.MessageEntries.Add(new SpineTimeline { Kind = SpineTimelineKind.Attachment, Index = i, Times = { 0f }, Names = { "end" }, NamesAbsent = { false } }.ToByteString());
		}
		for (int i = 0; i < 2; i++)
		{
			animation.Entries.Add([(int)SpineTimelineKind.Deform, 0, 1, (int)SpineTimelineStorage.Message]);
			animation.MessageEntries.Add(new SpineTimeline
			{
				Kind = SpineTimelineKind.Deform,
				DeformSlot = i,
				DeformAttachment = i == 0 ? "weighted" : "end",
				Times = { 0f },
				Counts = { 2 },
				Integers = { 0 },
				Vertices = { 4f, -2f }
			}.ToByteString());
		}
		using var master = new SqliteConnection($"Data Source={ResourceDatabases.MasterPath(root, Version)};Pooling=False");
		using var prefab = new SqliteConnection($"Data Source={ResourceDatabases.PrefabPath(root, Version)};Pooling=False");
		master.Open(); prefab.Open();
		using var tables = master.CreateCommand();
		tables.CommandText = "CREATE TABLE unit_data(unit_id); CREATE TABLE skill_data(skill_id); CREATE TABLE enemy_parameter(enemy_id);";
		tables.ExecuteNonQuery();
		using var command = prefab.CreateCommand();
		command.CommandText = """
			CREATE TABLE prefab_meta(key, value);
			INSERT INTO prefab_meta VALUES ('schema_version','12'), ('unity_version','6000.0.58f2'), ('resource_version','200001010000');
			CREATE TABLE unit_prefab_closure(prefab_id, closure);
			INSERT INTO unit_prefab_closure VALUES (900101,$tip),(900102,$wing);
			CREATE TABLE skeleton(kind, key, setup);
			INSERT INTO skeleton VALUES (1,'900101',$setup),(2,'spine_sdmodechange_900101_1.unity3d',$setup);
			CREATE TABLE bundle(bundle_id, name);
			INSERT INTO bundle VALUES (1,'spine_sdnormal_900101.unity3d'),(2,'spine_900101_battle.cysp.unity3d'),(3,'spine_sdmodechange_900101_1.unity3d');
			CREATE TABLE spine_asset(bundle_id, kind, mix);
			INSERT INTO spine_asset VALUES (1,1,$mix),(3,3,$mix);
			CREATE TABLE animation(bundle_id, anim_index, name, timelines);
			INSERT INTO animation VALUES (2,0,'move',$packed),(3,0,'move',$message);
			""";
		command.Parameters.AddWithValue("$tip", new PrefabClosure { FormatVersion = 1, BoneNames = { "Tip" } }.ToByteArray());
		command.Parameters.AddWithValue("$wing", new PrefabClosure { FormatVersion = 1, BoneNames = { "Wing" } }.ToByteArray());
		command.Parameters.AddWithValue("$setup", LZ4Pickler.Pickle(setup.ToByteArray()));
		command.Parameters.AddWithValue("$mix", new SpineMix { FormatVersion = 1 }.ToByteArray());
		byte[] bytes = animation.ToByteArray();
		command.Parameters.AddWithValue("$packed", LZ4Pickler.Pickle(bytes));
		// An unknown protobuf field makes the mode animation use the general decoder.
		byte[] general = [.. bytes, 0x48, 0];
		command.Parameters.AddWithValue("$message", LZ4Pickler.Pickle(general));
		command.ExecuteNonQuery();
	}
}
