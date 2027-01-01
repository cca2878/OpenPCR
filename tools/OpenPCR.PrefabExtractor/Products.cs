using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Google.Protobuf;
using Pcr.Prefab;

namespace OpenPCR.PrefabExtractor;

/// <summary>
/// Schema 12 products. Each value is read the way the schema 11 host read it from the same JSON or protobuf
/// (floats through <see cref="JsonElement.GetSingle"/>), so the host builds the same objects from either schema.
/// Inputs the schema 11 host rejected on use are rejected here.
/// </summary>
internal static class Products
{
	/// <summary>Parse JSON text (an extracted Tree or a schema 11 column) for projection.</summary>
	public static JsonElement Json(string text) { using var document = JsonDocument.Parse(text); return document.RootElement.Clone(); }

	// ── Spine setup ────────────────────────────────────────────────────────

	/// <summary>A skeleton setup from its extracted JSON; <paramref name="unit"/> skeletons carry cysp_body_count.</summary>
	public static SkeletonSetup Setup(JsonElement raw, bool unit)
	{
		var setup = new SkeletonSetup { FormatVersion = 1, CyspBodyCount = unit ? checked((uint)raw.GetProperty("cysp_body_count").GetInt32()) : 0 };
		foreach (var input in raw.GetProperty("bones").EnumerateArray())
			setup.Bones.Add(new SpineBone
			{
				Name = input.GetProperty("name").GetString() ?? throw new InvalidDataException("Null bone name."),
				Parent = input.GetProperty("parent").GetInt32(),
				Rotation = input.GetProperty("rotation").GetSingle(),
				X = input.GetProperty("x").GetSingle(),
				Y = input.GetProperty("y").GetSingle(),
				ScaleX = input.GetProperty("scaleX").GetSingle(),
				ScaleY = input.GetProperty("scaleY").GetSingle(),
				ShearX = input.GetProperty("shearX").GetSingle(),
				ShearY = input.GetProperty("shearY").GetSingle(),
				Length = input.GetProperty("length").GetSingle(),
				TransformMode = input.GetProperty("transform_mode").GetInt32()
			});
		foreach (var input in raw.GetProperty("slots").EnumerateArray())
		{
			var slot = new SpineSlot { Name = input.GetProperty("name").GetString() ?? throw new InvalidDataException("Null slot name."), Bone = input.GetProperty("bone").GetInt32() };
			if (input.GetProperty("attachmentName").GetString() is { } attachment) slot.AttachmentName = attachment;
			setup.Slots.Add(slot);
		}
		foreach (var input in raw.GetProperty("constraints").EnumerateArray()) setup.Constraints.Add(Constraint(input));
		var defaultSkin = raw.GetProperty("default_skin");
		if (defaultSkin.ValueKind != JsonValueKind.Null) setup.DefaultSkin = Skin(defaultSkin);
		// The schema 11 reader skipped null named skins.
		foreach (var input in raw.GetProperty("named_skins").EnumerateArray()) if (input.ValueKind != JsonValueKind.Null) setup.NamedSkins.Add(Skin(input));
		return setup;
	}

	private static SpineConstraint Constraint(JsonElement input)
	{
		var constraint = new SpineConstraint
		{
			Name = input.GetProperty("name").GetString() ?? throw new InvalidDataException("Null constraint name."),
			Order = input.GetProperty("order").GetInt32(),
			Target = input.GetProperty("target").GetInt32()
		};
		foreach (var bone in input.GetProperty("bones").EnumerateArray()) constraint.Bones.Add(bone.GetInt32());
		var fields = input.EnumerateObject().Where(p => p.Name is not ("kind" or "name" or "order" or "bones" or "target")).ToList();
		switch (input.GetProperty("kind").GetString())
		{
			case "Transform":
				var transform = new SpineTransformConstraint();
				foreach (var field in fields)
					switch (field.Name)
					{
						case "local": transform.Local = field.Value.GetBoolean(); break;
						case "relative": transform.Relative = field.Value.GetBoolean(); break;
						case "offsetRotation": transform.OffsetRotation = field.Value.GetSingle(); break;
						case "offsetX": transform.OffsetX = field.Value.GetSingle(); break;
						case "offsetY": transform.OffsetY = field.Value.GetSingle(); break;
						case "offsetScaleX": transform.OffsetScaleX = field.Value.GetSingle(); break;
						case "offsetScaleY": transform.OffsetScaleY = field.Value.GetSingle(); break;
						case "offsetShearY": transform.OffsetShearY = field.Value.GetSingle(); break;
						case "rotateMix": transform.RotateMix = field.Value.GetSingle(); break;
						case "translateMix": transform.TranslateMix = field.Value.GetSingle(); break;
						case "scaleMix": transform.ScaleMix = field.Value.GetSingle(); break;
						case "shearMix": transform.ShearMix = field.Value.GetSingle(); break;
						default: throw new InvalidDataException("Unrepresented constraint field " + field.Name);
					}
				RequireFields(fields, 12, "Transform"); constraint.Transform = transform; break;
			case "Path":
				var path = new SpinePathConstraint();
				foreach (var field in fields)
					switch (field.Name)
					{
						case "positionMode": path.PositionMode = field.Value.GetInt32(); break;
						case "spacingMode": path.SpacingMode = field.Value.GetInt32(); break;
						case "rotateMode": path.RotateMode = field.Value.GetInt32(); break;
						case "offsetRotation": path.OffsetRotation = field.Value.GetSingle(); break;
						case "position": path.Position = field.Value.GetSingle(); break;
						case "spacing": path.Spacing = field.Value.GetSingle(); break;
						case "rotateMix": path.RotateMix = field.Value.GetSingle(); break;
						case "translateMix": path.TranslateMix = field.Value.GetSingle(); break;
						default: throw new InvalidDataException("Unrepresented constraint field " + field.Name);
					}
				RequireFields(fields, 8, "Path"); constraint.Path = path; break;
			default: throw new NotSupportedException("Unrepresented animation constraint " + input.GetProperty("kind").GetString());
		}
		return constraint;
	}

	// The schema 11 reader assigned whichever fields were present; every extracted constraint carries all of them.
	private static void RequireFields(List<JsonProperty> fields, int count, string kind)
	{
		if (fields.Count != count || fields.Select(f => f.Name).Distinct(StringComparer.Ordinal).Count() != count) throw new InvalidDataException(kind + " constraint fields are incomplete.");
	}

	private static SpineSkin Skin(JsonElement input)
	{
		var skin = new SpineSkin { Name = input.GetProperty("name").GetString() ?? throw new InvalidDataException("Null skin name.") };
		foreach (var slotInput in input.GetProperty("slots").EnumerateArray())
		{
			var slot = new SpineSkinSlot { SlotIndex = slotInput.GetProperty("slot_index").GetInt32() };
			foreach (var item in slotInput.GetProperty("attachments").EnumerateArray())
			{
				var type = item.GetProperty("type").GetString() switch
				{
					"Region" => SpineAttachmentType.Region,
					"Point" => SpineAttachmentType.Point,
					"Mesh" => SpineAttachmentType.Mesh,
					"LinkedMesh" => SpineAttachmentType.LinkedMesh,
					"Clipping" => SpineAttachmentType.Clipping,
					"BoundingBox" => SpineAttachmentType.BoundingBox,
					"Path" => SpineAttachmentType.Path,
					var other => throw new InvalidDataException("Unrepresented attachment " + other)
				};
				var attachment = new SpineAttachment
				{
					Type = type,
					Name = item.GetProperty("name").GetString() ?? throw new InvalidDataException("Null attachment name."),
					Key = item.GetProperty("key").GetString() ?? throw new InvalidDataException("Null attachment key.")
				};
				if (type is SpineAttachmentType.BoundingBox or SpineAttachmentType.Path)
				{
					var bones = item.GetProperty("bones");
					attachment.Weighted = bones.ValueKind != JsonValueKind.Null;
					if (attachment.Weighted) foreach (var bone in bones.EnumerateArray()) attachment.Bones.Add(bone.GetInt32());
					attachment.VertexCount = item.GetProperty("vertex_count").GetInt32();
					foreach (var vertex in item.GetProperty("vertices").EnumerateArray()) attachment.Vertices.Add(vertex.GetSingle());
				}
				if (type == SpineAttachmentType.Path)
				{
					attachment.Closed = item.GetProperty("closed").GetBoolean(); attachment.ConstantSpeed = item.GetProperty("constantSpeed").GetBoolean();
					foreach (var length in item.GetProperty("lengths").EnumerateArray()) attachment.Lengths.Add(length.GetSingle());
				}
				slot.Attachments.Add(attachment);
			}
			skin.Slots.Add(slot);
		}
		return skin;
	}

	/// <summary>The mixing settings of a SkeletonDataAsset.</summary>
	public static SpineMix Mix(JsonElement asset)
	{
		var mix = new SpineMix { FormatVersion = 1, DefaultMix = asset.GetProperty("defaultMix").GetSingle() };
		var from = asset.GetProperty("fromAnimation"); var to = asset.GetProperty("toAnimation"); var durations = asset.GetProperty("duration");
		if (from.GetArrayLength() != to.GetArrayLength() || from.GetArrayLength() != durations.GetArrayLength()) throw new InvalidDataException("animation mix arrays differ.");
		for (int i = 0; i < from.GetArrayLength(); i++)
			mix.Entries.Add(new SpineMixEntry
			{
				From = from[i].GetString() ?? throw new InvalidDataException("Null mix animation."),
				To = to[i].GetString() ?? throw new InvalidDataException("Null mix animation."),
				Duration = durations[i].GetSingle()
			});
		return mix;
	}

	// ── Spine animations ──────────────────────────────────────────────────

	/// <summary>
	/// Column form of one animation. Pose timelines whose frames the host reader accepts are stored in the columns;
	/// others keep their message, so the host rejects them where the schema 11 reader did.
	/// </summary>
	public static SpineAnimation Animation(IReadOnlyList<SpineTimeline> timelines, double duration)
	{
		var animation = new SpineAnimation { FormatVersion = 2, Duration = duration };
		var curveTypes = new List<byte>();
		foreach (var t in timelines)
		{
			var kind = t.Kind; int count = t.Times.Count;
			bool pose = kind is SpineTimelineKind.Rotate or SpineTimelineKind.Translate or SpineTimelineKind.Scale or SpineTimelineKind.Shear;
			var storage = SpineTimelineStorage.Message;
			if (pose && count > 0)
			{
				int width = kind == SpineTimelineKind.Rotate ? 1 : 2, curves = 0; bool ok = t.Values.Count == count * width && t.CurveTypes.Length == count - 1;
				if (ok) foreach (byte c in t.CurveTypes.Span) { if (c == 2) curves++; else if (c > 2) ok = false; }
				if (ok && t.CurveParams.Count >= curves * 4)
				{
					storage = SpineTimelineStorage.Pose;
					for (int i = 0; i < count; i++)
					{
						animation.PoseFrames.Add(t.Times[i]);
						for (int k = 0; k < width; k++) animation.PoseFrames.Add(t.Values[i * width + k]);
					}
					curveTypes.AddRange(t.CurveTypes.Span.ToArray());
					for (int i = 0; i < curves * 4; i++) animation.PoseCurveParams.Add(t.CurveParams[i]);
				}
			}
			else if (kind is SpineTimelineKind.Color or SpineTimelineKind.TwoColor && count > 0 || kind == SpineTimelineKind.DrawOrder) storage = SpineTimelineStorage.Identity;
			if (storage == SpineTimelineStorage.Message) animation.MessageEntries.Add(ByteString.CopyFrom(PrefabSerialization.Encode(t)));
			animation.Entries.Add((int)kind); animation.Entries.Add(t.Index); animation.Entries.Add(count); animation.Entries.Add((int)storage);
		}
		animation.PoseCurveTypes = ByteString.CopyFrom(curveTypes.ToArray());
		return animation;
	}

	/// <summary>A skill-effect animation from its property identities: identity entries, and Deform as a message entry.</summary>
	public static SpineAnimation EffectAnimation(JsonElement properties, double duration)
	{
		var animation = new SpineAnimation { FormatVersion = 2, Duration = duration, PoseCurveTypes = ByteString.Empty };
		foreach (var property in properties.EnumerateArray())
		{
			string name = property[0].GetString() ?? throw new InvalidDataException("Unknown effect timeline identity.");
			if (name == "Deform")
			{
				if (property.GetArrayLength() != 4 || property[1].GetInt32() < 0 || property[2].GetInt32() < 0 || string.IsNullOrEmpty(property[3].GetString()))
					throw new InvalidDataException("Invalid authored effect Deform identity.");
				var deform = new SpineTimeline { Kind = SpineTimelineKind.Deform, Index = property[1].GetInt32(), DeformSlot = property[2].GetInt32(), DeformAttachment = property[3].GetString()! };
				animation.MessageEntries.Add(ByteString.CopyFrom(PrefabSerialization.Encode(deform)));
				animation.Entries.Add((int)SpineTimelineKind.Deform); animation.Entries.Add(deform.Index); animation.Entries.Add(0); animation.Entries.Add((int)SpineTimelineStorage.Message);
				continue;
			}
			var kind = name switch
			{
				"Rotate" => SpineTimelineKind.Rotate,
				"Translate" => SpineTimelineKind.Translate,
				"Scale" => SpineTimelineKind.Scale,
				"Shear" => SpineTimelineKind.Shear,
				"Attachment" => SpineTimelineKind.Attachment,
				"Color" => SpineTimelineKind.Color,
				"Event" => SpineTimelineKind.Event,
				"DrawOrder" => SpineTimelineKind.DrawOrder,
				"IkConstraint" => SpineTimelineKind.IkConstraint,
				"TransformConstraint" => SpineTimelineKind.TransformConstraint,
				"PathConstraintPosition" => SpineTimelineKind.PathConstraintPosition,
				"PathConstraintSpacing" => SpineTimelineKind.PathConstraintSpacing,
				"PathConstraintMix" => SpineTimelineKind.PathConstraintMix,
				"TwoColor" => SpineTimelineKind.TwoColor,
				_ => throw new InvalidDataException("Unknown effect timeline identity.")
			};
			animation.Entries.Add((int)kind); animation.Entries.Add(property[1].GetInt32()); animation.Entries.Add(0); animation.Entries.Add((int)SpineTimelineStorage.Identity);
		}
		return animation;
	}

	// ── Effects ────────────────────────────────────────────────────────────

	public const string BoneTimeLineClass = "EffectBoneTimeLineData";

	public const uint EffectFormat = 2;

	/// <summary>The fields the host reads from one effect component. A bone timeline component is rejected by the host before any field is read.</summary>
	public static EffectComponent Component(string componentClass, JsonElement data)
	{
		var component = new EffectComponent { FormatVersion = 1 };
		if (componentClass == BoneTimeLineClass) return component;
		component.Enabled = data.GetProperty("m_Enabled").GetInt32();
		component.IsCommon = data.GetProperty("isCommon").GetInt32();
		component.SeType = data.GetProperty("seType").GetInt32();
		foreach (var pointer in data.GetProperty("TweenerList").EnumerateArray()) component.Tweeners.Add(Pointer(pointer));
		component.TweenRotCount = data.GetProperty("TweenRotList").GetArrayLength();
		if (Block(data, "HitDelay", "MoveRate", "startRotate", "endRotate", "MoveType", "ColliderBox"))
		{
			var box = data.GetProperty("ColliderBox");
			component.Firearm = new EffectFirearm
			{
				HitDelay = data.GetProperty("HitDelay").GetSingle(),
				MoveRate = data.GetProperty("MoveRate").GetSingle(),
				Duration = data.GetProperty("duration").GetSingle(),
				StartRotate = data.GetProperty("startRotate").GetSingle(),
				EndRotate = data.GetProperty("endRotate").GetSingle(),
				MoveType = data.GetProperty("MoveType").GetInt32(),
				ColliderCenter = Vector3(box.GetProperty("m_Center")),
				ColliderExtent = Vector3(box.GetProperty("m_Extent"))
			};
		}
		if (Block(data, "WalkEffectPrefabLeft", "moveDuration", "sortChangeTime", "targetPosition"))
		{
			var arm = new EffectSpineFireArm
			{
				SkillId = data.GetProperty("skillId").GetInt32(),
				Index = data.GetProperty("index").GetInt32(),
				SortOrder = data.GetProperty("sortOrder").GetInt32(),
				SortOrderType = data.GetProperty("sortOrderType").GetInt32(),
				MoveDuration = data.GetProperty("moveDuration").GetSingle(),
				SortChangeTime = data.GetProperty("sortChangeTime").GetSingle(),
				IsLeftDir = data.GetProperty("isLeftDir").GetInt32(),
				TargetPosition = Vector3(data.GetProperty("targetPosition"))
			};
			foreach (var pointer in data.GetProperty("WalkEffectPrefab").EnumerateArray()) arm.WalkEffectPrefab.Add(Pointer(pointer));
			foreach (var pointer in data.GetProperty("WalkEffectPrefabLeft").EnumerateArray()) arm.WalkEffectPrefabLeft.Add(Pointer(pointer));
			component.SpineFireArm = arm;
		}
		if (Block(data, "ReturnWalkEffectPrefab", "AttackEffectPrefab", "shake"))
		{
			var shake = data.GetProperty("shake");
			component.SpineCowFireArm = new EffectSpineCowFireArm
			{
				WalkEffectPrefab = Pointer(data.GetProperty("WalkEffectPrefab")),
				ReturnWalkEffectPrefab = Pointer(data.GetProperty("ReturnWalkEffectPrefab")),
				AttackEffectPrefab = Pointer(data.GetProperty("AttackEffectPrefab")),
				SkillId = data.GetProperty("skillId").GetInt32(),
				Index = data.GetProperty("index").GetInt32(),
				IsLeftDir = data.GetProperty("isLeftDir").GetInt32(),
				Shake = new EffectShake
				{
					ShakeType = shake.GetProperty("ShakeType").GetInt32(),
					TargetMotion = shake.GetProperty("TargetMotion").GetInt32(),
					StartTime = shake.GetProperty("StartTime").GetSingle(),
					Duration = shake.GetProperty("Duration").GetSingle(),
					StartAmplitude = shake.GetProperty("StartAmplitude").GetSingle(),
					EndAmplitude = shake.GetProperty("EndAmplitude").GetSingle(),
					StartFrequency = shake.GetProperty("StartFrequency").GetSingle(),
					EndFrequency = shake.GetProperty("EndFrequency").GetSingle(),
					Rotation = shake.GetProperty("Rotation").GetSingle()
				}
			};
		}
		if (Block(data, "BoneFollowEffectPrefab", "Roop", "ConsiderCutInSkip", "useFrontToBack", "isFrontSort", "frontToBackTime"))
		{
			var normal = new EffectNormal
			{
				TweenPosition = Pointer(data.GetProperty("TweenPosition")),
				SkillId = data.GetProperty("skillId").GetInt32(),
				Index = data.GetProperty("index").GetInt32(),
				SortOrder = data.GetProperty("sortOrder").GetInt32(),
				SortOrderType = data.GetProperty("sortOrderType").GetInt32(),
				Roop = data.GetProperty("Roop").GetInt32(),
				ConsiderCutInSkip = data.GetProperty("ConsiderCutInSkip").GetInt32(),
				UseFrontToBack = data.GetProperty("useFrontToBack").GetInt32(),
				IsFrontSort = data.GetProperty("isFrontSort").GetInt32(),
				FrontToBackTime = data.GetProperty("frontToBackTime").GetSingle()
			};
			foreach (var record in data.GetProperty("BoneFollowEffectPrefab").EnumerateArray())
				normal.BoneFollowEffectPrefab.Add(new EffectBoneFollow
				{
					Prefab = Pointer(record.GetProperty("Prefab")),
					PrefabLeft = Pointer(record.GetProperty("PrefabLeft")),
					Time = record.GetProperty("Time").GetSingle(),
					SummonSkillIndex = record.GetProperty("SummonSkillIndex").GetInt32(),
					TargetBoneName = record.GetProperty("TargetBoneName").GetString() ?? throw new InvalidDataException("Null bone follow target bone."),
					IsTrackRotation = record.GetProperty("IsTrackRotation").GetInt32(),
					EffectDifficlty = record.GetProperty("EffectDifficlty").GetInt32()
				});
			component.Normal = normal;
		}
		if (Block(data, "Star1NormalIndex", "Star3NormalIndex", "Star6NormalIndex", "Star1ShadowIndex", "Star3ShadowIndex", "Star6ShadowIndex", "Star1SkinId", "Star3SkinId", "Star6SkinId"))
			component.Star3Shadow = new EffectStar3Shadow
			{
				Star1NormalIndex = data.GetProperty("Star1NormalIndex").GetInt32(),
				Star3NormalIndex = data.GetProperty("Star3NormalIndex").GetInt32(),
				Star6NormalIndex = data.GetProperty("Star6NormalIndex").GetInt32(),
				Star1ShadowIndex = data.GetProperty("Star1ShadowIndex").GetInt32(),
				Star3ShadowIndex = data.GetProperty("Star3ShadowIndex").GetInt32(),
				Star6ShadowIndex = data.GetProperty("Star6ShadowIndex").GetInt32(),
				Star1SkinId = data.GetProperty("Star1SkinId").GetInt32(),
				Star3SkinId = data.GetProperty("Star3SkinId").GetInt32(),
				Star6SkinId = data.GetProperty("Star6SkinId").GetInt32()
			};
		if (Block(data, "setSortBack", "exceptOwner", "additiveColor", "multiplyColor"))
			component.ChangeColor = new EffectChangeColor
			{
				StartDuration = data.GetProperty("startDuration").GetSingle(),
				Duration = data.GetProperty("duration").GetSingle(),
				EndDuration = data.GetProperty("endDuration").GetSingle(),
				SetSortBack = data.GetProperty("setSortBack").GetInt32(),
				ExceptOwner = data.GetProperty("exceptOwner").GetInt32(),
				AdditiveColor = Color(data.GetProperty("additiveColor")),
				MultiplyColor = Color(data.GetProperty("multiplyColor"))
			};
		if (Block(data, "startTimeScale", "timeScale"))
			component.ChangeSpeed = new EffectChangeSpeed
			{
				StartTimeScale = data.GetProperty("startTimeScale").GetSingle(),
				StartDuration = data.GetProperty("startDuration").GetSingle(),
				Duration = data.GetProperty("duration").GetSingle(),
				EndDuration = data.GetProperty("endDuration").GetSingle(),
				TimeScale = data.GetProperty("timeScale").GetSingle(),
				StartEasingType = data.GetProperty("startEasingType").GetInt32(),
				EndEasingType = data.GetProperty("endEasingType").GetInt32()
			};
		if (Block(data, "startAngle", "angle", "centerPos", "reverseMode"))
		{
			var center = data.GetProperty("centerPos");
			component.ChangeRotate = new EffectChangeRotate
			{
				StartAngle = data.GetProperty("startAngle").GetSingle(),
				StartDuration = data.GetProperty("startDuration").GetSingle(),
				Duration = data.GetProperty("duration").GetSingle(),
				EndDuration = data.GetProperty("endDuration").GetSingle(),
				Angle = data.GetProperty("angle").GetSingle(),
				StartEasingType = data.GetProperty("startEasingType").GetInt32(),
				EndEasingType = data.GetProperty("endEasingType").GetInt32(),
				CenterPos = new EffectVector2 { X = center.GetProperty("x").GetSingle(), Y = center.GetProperty("y").GetSingle() },
				ReverseMode = data.GetProperty("reverseMode").GetInt32()
			};
		}
		if (Block(data, "EndEffectPrefab", "IsBehindSortBackBoss", "DisplayCenter", "EndDuration"))
			component.Field = new EffectField
			{
				EndEffectPrefabCount = data.GetProperty("EndEffectPrefab").GetArrayLength(),
				IsBehindSortBackBoss = data.GetProperty("IsBehindSortBackBoss").GetInt32(),
				DisplayCenter = data.GetProperty("DisplayCenter").GetInt32(),
				EndDuration = data.GetProperty("EndDuration").GetSingle()
			};
		if (Block(data, "Radius", "Roll", "Yaw", "angularVelocity", "FollowXY", "Children"))
			component.Circle = new EffectCircle
			{
				Duration = data.GetProperty("duration").GetSingle(),
				Radius = data.GetProperty("Radius").GetSingle(),
				Roll = data.GetProperty("Roll").GetSingle(),
				Yaw = data.GetProperty("Yaw").GetSingle(),
				AngularVelocity = data.GetProperty("angularVelocity").GetSingle(),
				FollowXy = data.GetProperty("FollowXY").GetInt32(),
				ChildrenCount = data.GetProperty("Children").GetArrayLength()
			};
		if (Block(data, "CountEndEffectData"))
		{
			var countDown = new EffectCountDown();
			foreach (var record in data.GetProperty("CountEndEffectData").EnumerateArray())
				countDown.CountEndEffectData.Add(new EffectCountEnd { Prefab = Pointer(record.GetProperty("Prefab")), PrefabLeft = Pointer(record.GetProperty("PrefabLeft")), Time = record.GetProperty("Time").GetSingle() });
			component.CountDown = countDown;
		}
		if (Block(data, "blueEffectData"))
		{
			var blur = data.GetProperty("blueEffectData");
			component.Blur = new EffectBlur
			{
				StartTime = blur.GetProperty("StartTime").GetSingle(),
				Value = blur.GetProperty("Value").GetSingle(),
				StartDuration = blur.GetProperty("StartDuration").GetSingle(),
				Duration = blur.GetProperty("Duration").GetSingle(),
				EndDuration = blur.GetProperty("EndDuration").GetSingle()
			};
		}
		if (Block(data, "displayType", "startHpPercentage"))
			component.AwakeUbNoneStop = new EffectAwakeUbNoneStop { DisplayType = data.GetProperty("displayType").GetInt32(), StartHpPercentage = data.GetProperty("startHpPercentage").GetSingle() };
		if (Block(data, "stopAnimationName"))
			component.MimiSword = new EffectMimiSword { StopAnimationName = data.GetProperty("stopAnimationName").GetString() ?? throw new InvalidDataException("Null stop animation name.") };
		if (Block(data, "shadowSkinTextureSetting"))
		{
			var shadow = new EffectShadowSkinChange();
			foreach (var setting in data.GetProperty("shadowSkinTextureSetting").EnumerateArray()) shadow.SkinId.Add(setting.GetProperty("SkinId").GetInt32());
			component.ShadowSkinChange = shadow;
		}
		return component;
	}

	/// <summary>A reader block is present when the component serializes all of its marker fields; a partial block is an extraction error.</summary>
	private static bool Block(JsonElement data, params string[] markers)
	{
		int present = markers.Count(name => data.TryGetProperty(name, out _));
		if (present == 0) return false;
		if (present != markers.Length) throw new InvalidDataException("Effect component carries part of the fields " + string.Join(", ", markers));
		return true;
	}

	public static Pptr Pointer(JsonElement pointer) => new() { FileId = pointer.GetProperty("m_FileID").GetInt32(), PathId = pointer.GetProperty("m_PathID").GetInt64() };
	private static EffectVector3 Vector3(JsonElement v) => new() { X = v.GetProperty("x").GetSingle(), Y = v.GetProperty("y").GetSingle(), Z = v.GetProperty("z").GetSingle() };
	private static EffectColor Color(JsonElement c) => new() { R = c.GetProperty("r").GetSingle(), G = c.GetProperty("g").GetSingle(), B = c.GetProperty("b").GetSingle(), A = c.GetProperty("a").GetSingle() };

	/// <summary>The completion fields of a UITweener component.</summary>
	public static EffectTweener Tweener(JsonElement data)
	{
		var tweener = new EffectTweener { FormatVersion = 1, OnFinishedCount = data.GetProperty("onFinished").GetArrayLength(), EventReceiver = Pointer(data.GetProperty("eventReceiver")) };
		if (data.GetProperty("callWhenFinished").GetString() is { } call) tweener.CallWhenFinished = call;
		return tweener;
	}

	/// <summary>An ExSkillScriptable. Duplicate JSON properties were rejected by the schema 11 reader.</summary>
	public static EquipmentSkill Equipment(JsonElement data)
	{
		RejectDuplicateProperties(data);
		return new EquipmentSkill
		{
			FormatVersion = 1,
			KnockAnimationCurve = Curve(data.GetProperty("KnockAnimationCurve")),
			KnockDownAnimationCurve = Curve(data.GetProperty("KnockDownAnimationCurve")),
			EffectType = data.GetProperty("EffectType").GetInt32()
		};
	}

	private static Curve Curve(JsonElement source)
	{
		var curve = new Curve { PreInfinity = source.GetProperty("m_PreInfinity").GetInt32(), PostInfinity = source.GetProperty("m_PostInfinity").GetInt32(), RotationOrder = source.GetProperty("m_RotationOrder").GetInt32() };
		foreach (var key in source.GetProperty("m_Curve").EnumerateArray())
			curve.Keys.Add(new CurveKey
			{
				Time = key.GetProperty("time").GetSingle(),
				Value = key.GetProperty("value").GetSingle(),
				InSlope = key.GetProperty("inSlope").GetSingle(),
				OutSlope = key.GetProperty("outSlope").GetSingle(),
				InWeight = key.GetProperty("inWeight").GetSingle(),
				OutWeight = key.GetProperty("outWeight").GetSingle(),
				WeightedMode = key.GetProperty("weightedMode").GetInt32()
			});
		return curve;
	}

	private static void RejectDuplicateProperties(JsonElement element)
	{
		switch (element.ValueKind)
		{
			case JsonValueKind.Object:
				var names = new HashSet<string>(StringComparer.Ordinal);
				foreach (var property in element.EnumerateObject())
				{
					if (!names.Add(property.Name)) throw new InvalidDataException("Duplicate JSON property: " + property.Name);
					RejectDuplicateProperties(property.Value);
				}
				break;
			case JsonValueKind.Array:
				foreach (var item in element.EnumerateArray()) RejectDuplicateProperties(item);
				break;
		}
	}
}
