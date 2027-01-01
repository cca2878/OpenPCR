using global::Elements;
using global::OpenPCR.AnimKit;
using global::OpenPCR.Host;
using global::OpenPCR.Runtime.Api;
using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Google.Protobuf;
using Microsoft.Data.Sqlite;
using Pcr.Prefab;
using Animation = global::OpenPCR.AnimKit.Animation;

namespace OpenPCR.Host;

/// <summary>Named extracted pose and binary inputs. Runtime pose evaluation stays in AnimKit.</summary>
internal sealed class AnimKitInputs
{
	private readonly SqliteConnection database;
	private static readonly ConditionalWeakTable<BattleAnimKitController, object> zeroMixRenderEffects = new();
	private static readonly ConditionalWeakTable<BattleAnimKitController, HashSet<(int Type, int Index)>> unitAnimations = new();
	private static readonly Func<global::OpenPCR.AnimKit.AnimationState, object?> stateEvent = CompileFieldGetter<global::OpenPCR.AnimKit.AnimationState, object?>("Event");
	private static readonly Func<global::OpenPCR.AnimKit.AnimationState, ExposedList<TrackEntry>> stateTracks = CompileFieldGetter<global::OpenPCR.AnimKit.AnimationState, ExposedList<TrackEntry>>("tracks");
	private static readonly Func<TrackEntry, TrackEntry?> trackMixingFrom = CompileFieldGetter<TrackEntry, TrackEntry?>("mixingFrom");
	private static readonly Func<TrackEntry, float> trackMixDuration = CompileFieldGetter<TrackEntry, float>("mixDuration");
	private static readonly Func<TrackEntry, object?> trackEvent = CompileFieldGetter<TrackEntry, object?>("Event");
	private static readonly Func<Elements.Battle.BattleManager, List<BattleAnimKitController>> managerSpines = CompileFieldGetter<Elements.Battle.BattleManager, List<BattleAnimKitController>>("unitSpineControllerList");
	private static readonly ConcurrentDictionary<int, PropertyOnly> propertyOnlyCache = new();
	private static readonly ConcurrentDictionary<int, RenderAttachments> renderAttachmentsCache = new();
	private static readonly RenderDrawOrder sharedRenderDrawOrder = new(0);
	private static readonly Action<BattleAnimKitController, List<Slot>> setCtrlSeparatorSlots = CompileFieldSetter<BattleAnimKitController, List<Slot>>("separatorSlots");
	private static readonly Action<BattleAnimKitController, string[]> setCtrlSeparatorSlotNames = CompileFieldSetter<BattleAnimKitController, string[]>("separatorSlotNames");
	private static readonly Action<BattleAnimKitController, Dictionary<Skin.AttachmentKeyTuple, Attachment>> setCtrlDefaultAttachmentDic = CompileFieldSetter<BattleAnimKitController, Dictionary<Skin.AttachmentKeyTuple, Attachment>>("defaultAttachmentDic");
	private static readonly Action<BattleAnimKitController, Skin> setCtrlDefaultSkin = CompileFieldSetter<BattleAnimKitController, Skin>("DefaultSkin");
	private static readonly Action<BattleAnimKitController, Shader[]> setCtrlChildObjectShader = CompileFieldSetter<BattleAnimKitController, Shader[]>("currentChildObjectShader");
	private static readonly Action<BattleAnimKitController, ColorShader> setCtrlColorShader = CompileFieldSetter<BattleAnimKitController, ColorShader>("colorShader");
	private static readonly Action<BattleAnimKitController, string> setCtrlAnimeName = CompilePropertySetter<BattleAnimKitController, string>("AnimeName");
	private static readonly Action<BattleAnimKitController, int> setCtrlUnitId = CompilePropertySetter<BattleAnimKitController, int>("UnitId");
	private static readonly Action<BattleAnimKitController, int> setCtrlMotionType = CompilePropertySetter<BattleAnimKitController, int>("MotionType");
	private static readonly Action<BattleAnimKitController, int> setCtrlSkinId = CompileFieldSetter<BattleAnimKitController, int>("skinId");
	private static readonly Action<BattleAnimKitController, eAnimKitType> setCtrlSpineType = CompileFieldSetter<BattleAnimKitController, eAnimKitType>("spineType");
	private static readonly Action<BattleAnimKitController, float> setCtrlTimeScaleMain = CompileFieldSetter<BattleAnimKitController, float>("timeScaleMain");
	private static readonly Action<BattleAnimKitController, float> setCtrlTimeScaleForEffect = CompileFieldSetter<BattleAnimKitController, float>("timeScaleForEffect");
	private static readonly Action<BattleAnimKitController> callCtrlEntryCallBack = CompileMethodAction<BattleAnimKitController>("EntryCallBack");
	private static readonly Action<AnimationStateData, float> setStateDataDefaultMix = CompileFieldSetter<AnimationStateData, float>("defaultMix");
	private static readonly Func<SkeletonData, Dictionary<string, Animation>> getSkeletonAnimations = CompileFieldGetter<SkeletonData, Dictionary<string, Animation>>("animations");
	private static readonly Func<SkeletonData, ExposedList<BoneData>> getSkeletonBones = CompileFieldGetter<SkeletonData, ExposedList<BoneData>>("bones");
	private static readonly Func<SkeletonData, ExposedList<SlotData>> getSkeletonSlots = CompileFieldGetter<SkeletonData, ExposedList<SlotData>>("slots");
	private static readonly Func<SkeletonData, ExposedList<TransformConstraintData>> getSkeletonTransformConstraints = CompileFieldGetter<SkeletonData, ExposedList<TransformConstraintData>>("transformConstraints");
	private static readonly Func<SkeletonData, ExposedList<PathConstraintData>> getSkeletonPathConstraints = CompileFieldGetter<SkeletonData, ExposedList<PathConstraintData>>("pathConstraints");
	private static readonly Func<SkeletonData, ExposedList<Skin>> getSkeletonSkins = CompileFieldGetter<SkeletonData, ExposedList<Skin>>("skins");
	private static readonly Action<BoneData, float> setBoneRotation = CompileFieldSetter<BoneData, float>("rotation");
	private static readonly Action<BoneData, float> setBoneX = CompileFieldSetter<BoneData, float>("x");
	private static readonly Action<BoneData, float> setBoneY = CompileFieldSetter<BoneData, float>("y");
	private static readonly Action<BoneData, float> setBoneScaleX = CompileFieldSetter<BoneData, float>("scaleX");
	private static readonly Action<BoneData, float> setBoneScaleY = CompileFieldSetter<BoneData, float>("scaleY");
	private static readonly Action<BoneData, float> setBoneShearX = CompileFieldSetter<BoneData, float>("shearX");
	private static readonly Action<BoneData, float> setBoneShearY = CompileFieldSetter<BoneData, float>("shearY");
	private static readonly Action<BoneData, float> setBoneLength = CompileFieldSetter<BoneData, float>("length");
	private static readonly Action<BoneData, TransformMode> setBoneTransformMode = CompileFieldSetter<BoneData, TransformMode>("transformMode");
	private static readonly Action<SlotData, string?> setSlotAttachmentName = CompileFieldSetter<SlotData, string?>("attachmentName");
	private static readonly Action<VertexAttachment, int[]?> setVertexBones = CompileFieldSetter<VertexAttachment, int[]?>("bones");
	private static readonly Action<VertexAttachment, int> setVertexWorldLength = CompileFieldSetter<VertexAttachment, int>("worldVerticesLength");
	private static readonly Action<VertexAttachment, float[]> setVertexVertices = CompileFieldSetter<VertexAttachment, float[]>("vertices");
	private static readonly Action<PathAttachment, bool> setPathClosed = CompileFieldSetter<PathAttachment, bool>("closed");
	private static readonly Action<PathAttachment, bool> setPathConstantSpeed = CompileFieldSetter<PathAttachment, bool>("constantSpeed");
	private static readonly Action<PathAttachment, float[]> setPathLengths = CompileFieldSetter<PathAttachment, float[]>("lengths");
	private static readonly Action<EventTimeline, float[]> setEventTimelineFrames = CompileFieldSetter<EventTimeline, float[]>("frames");
	internal static List<BattleAnimKitController> Spines(Elements.Battle.BattleManager manager) => managerSpines(manager);
	private static PropertyOnly SharedPropertyOnly(int propertyId)
		=> propertyOnlyCache.TryGetValue(propertyId, out var cached) ? cached : propertyOnlyCache.GetOrAdd(propertyId, static id => new PropertyOnly(id));
	private static RenderAttachments SharedRenderAttachments(int count, int slotIndex)
	{
		if (count < 0) return new RenderAttachments(count, slotIndex);
		return renderAttachmentsCache.TryGetValue(slotIndex, out var cached) ? cached : renderAttachmentsCache.GetOrAdd(slotIndex, static slot => new RenderAttachments(0, slot));
	}
	private static RenderDrawOrder SharedRenderDrawOrder(int count) => count < 0 ? new RenderDrawOrder(count) : sharedRenderDrawOrder;
	private static Func<TTarget, TValue> CompileFieldGetter<TTarget, TValue>(string name)
	{
		FieldInfo? field = null;
		for (Type? t = typeof(TTarget); t is not null && field is null; t = t.BaseType)
			field = t.GetField(name, RuntimeBinding.Members | BindingFlags.DeclaredOnly);
		if (field is null) throw new MissingFieldException(typeof(TTarget).FullName, name);
		var target = Expression.Parameter(typeof(TTarget));
		Expression access = Expression.Field(target, field);
		if (access.Type != typeof(TValue)) access = Expression.Convert(access, typeof(TValue));
		return Expression.Lambda<Func<TTarget, TValue>>(access, target).Compile();
	}
	private static Action<TTarget, TValue> CompileFieldSetter<TTarget, TValue>(string name)
	{
		MemberInfo? member = null;
		for (Type? t = typeof(TTarget); t is not null && member is null; t = t.BaseType)
		{
			var property = t.GetProperty(name, RuntimeBinding.Members | BindingFlags.DeclaredOnly);
			if (property?.SetMethod is not null) member = property;
			else member = t.GetField(name, RuntimeBinding.Members | BindingFlags.DeclaredOnly);
		}
		if (member is null) throw new MissingMemberException(typeof(TTarget).FullName, name);
		var target = Expression.Parameter(typeof(TTarget));
		var value = Expression.Parameter(typeof(TValue));
		if (member is PropertyInfo prop)
		{
			Expression converted = prop.PropertyType == typeof(TValue) ? value : Expression.Convert(value, prop.PropertyType);
			return Expression.Lambda<Action<TTarget, TValue>>(Expression.Call(target, prop.SetMethod!, converted), target, value).Compile();
		}
		var field = (FieldInfo)member;
		if (field.IsInitOnly) return (t, v) => field.SetValue(t, v);
		Expression convertedField = field.FieldType == typeof(TValue) ? value : Expression.Convert(value, field.FieldType);
		return Expression.Lambda<Action<TTarget, TValue>>(Expression.Assign(Expression.Field(target, field), convertedField), target, value).Compile();
	}
	private static Action<TTarget, TValue> CompilePropertySetter<TTarget, TValue>(string name)
	{
		PropertyInfo? property = null;
		for (Type? t = typeof(TTarget); t is not null && property is null; t = t.BaseType)
			property = t.GetProperty(name, RuntimeBinding.Members | BindingFlags.DeclaredOnly);
		if (property?.SetMethod is null) throw new MissingMemberException(typeof(TTarget).FullName, name);
		var target = Expression.Parameter(typeof(TTarget));
		var value = Expression.Parameter(typeof(TValue));
		Expression converted = property.PropertyType == typeof(TValue) ? value : Expression.Convert(value, property.PropertyType);
		return Expression.Lambda<Action<TTarget, TValue>>(Expression.Call(target, property.SetMethod, converted), target, value).Compile();
	}
	private static Action<TTarget> CompileMethodAction<TTarget>(string name)
	{
		MethodInfo? method = null;
		for (Type? t = typeof(TTarget); t is not null && method is null; t = t.BaseType)
			method = t.GetMethod(name, RuntimeBinding.Members | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
		if (method is null) throw new MissingMethodException(typeof(TTarget).FullName, name);
		var target = Expression.Parameter(typeof(TTarget));
		return Expression.Lambda<Action<TTarget>>(Expression.Call(target, method), target).Compile();
	}
	private readonly Dictionary<string, (SkeletonData Data, SpineMix Mix)> cache = new();
	private readonly List<(int Offset, int Length)> messageSlices = new();
	private readonly IReadOnlySet<string> logicBones;
	/// <param name="prefabs">The battle whose logic bone names the skeletons keep bone timelines for.</param>
	public AnimKitInputs(ResourceDatabases resources, BattlePrefabs prefabs) { database = resources.Prefab; logicBones = prefabs.LogicBoneNames; }

	/// <summary><c>skeleton.setup</c>: an <c>lz4proto</c> <c>SkeletonSetup</c> (Schema/spine_setup.proto). Kind 1 is a unit skeleton by key, kind 2 a mode-change bundle.</summary>
	private SkeletonSetup Setup(int kind, string key)
	{
		var command = PreparedStatements.Get(database, "SELECT setup FROM skeleton WHERE kind=$kind AND key=$key", ("$kind", SqliteType.Integer), ("$key", SqliteType.Text));
		command.Parameters["$kind"].Value = kind; command.Parameters["$key"].Value = key;
		var setup = Unpack(command.ExecuteScalar() ?? throw new InvalidDataException($"Missing skeleton {kind}: {key}"), SkeletonSetup.Parser);
		if (setup.FormatVersion != 1) throw new InvalidDataException("Unsupported skeleton setup format version: " + setup.FormatVersion);
		return setup;
	}
	/// <summary><c>spine_asset.mix</c> of a bundle: an uncompressed <c>SpineMix</c>. Kinds 1 and 2 are unit skins, 3 mode change, 4 skill effect.</summary>
	private SpineMix Mix(string bundle, int minKind, int maxKind)
	{
		var command = PreparedStatements.Get(database, "SELECT s.kind, s.mix FROM spine_asset s JOIN bundle b ON s.bundle_id=b.bundle_id WHERE b.name=$bundle", ("$bundle", SqliteType.Text));
		command.Parameters["$bundle"].Value = bundle;
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing spine_asset: " + bundle);
		long kind = reader.GetInt64(0);
		if (kind < minKind || kind > maxKind) throw new InvalidDataException($"spine_asset {bundle} has kind {kind}.");
		var mix = SpineMix.Parser.ParseFrom((byte[])reader.GetValue(1));
		if (mix.FormatVersion != 1) throw new InvalidDataException("Unsupported spine mix format version: " + mix.FormatVersion);
		return mix;
	}
	/// <summary>
	/// Animations of a bundle in original order: name and <c>lz4proto</c> <c>SpineAnimation</c> (Schema/spine_animation.proto).
	/// The statement is shared per connection, so callers finish one enumeration before starting another.
	/// </summary>
	private IEnumerable<(string Name, byte[] Timelines)> Animations(string bundle)
	{
		var command = PreparedStatements.Get(database, "SELECT a.name, a.timelines FROM animation a JOIN bundle b ON a.bundle_id=b.bundle_id WHERE b.name=$bundle ORDER BY a.anim_index", ("$bundle", SqliteType.Text));
		command.Parameters["$bundle"].Value = bundle;
		using var reader = command.ExecuteReader();
		while (reader.Read()) yield return (reader.GetString(0), (byte[])reader.GetValue(1));
	}
	/// <summary>An <c>lz4proto</c> column: a message compressed by <c>LZ4Pickler</c>, decompressed into a pooled buffer and parsed from it.</summary>
	private static T Unpack<T>(object value, MessageParser<T> parser) where T : IMessage<T>
	{
		var packed = value as byte[] ?? throw new InvalidDataException("Prefab compressed column must be an LZ4 pickle blob.");
		using var buffer = new PooledBufferWriter();
		K4os.Compression.LZ4.LZ4Pickler.Unpickle<PooledBufferWriter>(packed, buffer);
		return parser.ParseFrom(buffer.WrittenSpan);
	}
	private static void UnpackToBuffer(object value, PooledBufferWriter buffer)
	{
		var packed = value as byte[] ?? throw new InvalidDataException("Prefab compressed column must be an LZ4 pickle blob.");
		K4os.Compression.LZ4.LZ4Pickler.Unpickle<PooledBufferWriter>(packed, buffer);
	}
	private ref struct PackedSpineAnimation
	{
		public uint FormatVersion;
		public ReadOnlySpan<int> Entries;
		public ReadOnlySpan<float> PoseFrames;
		public ReadOnlySpan<byte> PoseCurveTypes;
		public ReadOnlySpan<float> PoseCurveParams;
		public double Duration;
	}
	private static bool TryReadVarint32(ReadOnlySpan<byte> data, ref int pos, out uint value)
	{
		value = 0; int shift = 0;
		while (pos < data.Length)
		{
			byte b = data[pos++];
			value |= (uint)(b & 0x7F) << shift;
			if ((b & 0x80) == 0) return true;
			shift += 7;
			if (shift >= 35) return false;
		}
		return false;
	}
	private static bool TryReadPackedSpineAnimation(ReadOnlySpan<byte> data, List<(int Offset, int Length)> messages, out PackedSpineAnimation result)
	{
		result = default;
		messages.Clear();
		if (!BitConverter.IsLittleEndian) return false;
		bool hasEntries = false, hasPoseFrames = false, hasCurveTypes = false, hasCurveParams = false;
		int pos = 0;
		while (pos < data.Length)
		{
			if (!TryReadVarint32(data, ref pos, out uint tag)) return false;
			uint field = tag >> 3, wire = tag & 7;
			switch (field)
			{
				case 1 when wire == 0:
					if (!TryReadVarint32(data, ref pos, out result.FormatVersion)) return false;
					break;
				case 3 when wire == 2:
					if (hasEntries || !TryReadVarint32(data, ref pos, out uint eLen) || eLen > (uint)(data.Length - pos) || (eLen & 3) != 0) return false;
					result.Entries = MemoryMarshal.Cast<byte, int>(data.Slice(pos, (int)eLen));
					pos += (int)eLen; hasEntries = true;
					break;
				case 4 when wire == 2:
					if (hasPoseFrames || !TryReadVarint32(data, ref pos, out uint fLen) || fLen > (uint)(data.Length - pos) || (fLen & 3) != 0) return false;
					result.PoseFrames = MemoryMarshal.Cast<byte, float>(data.Slice(pos, (int)fLen));
					pos += (int)fLen; hasPoseFrames = true;
					break;
				case 5 when wire == 2:
					if (hasCurveTypes || !TryReadVarint32(data, ref pos, out uint cLen) || cLen > (uint)(data.Length - pos)) return false;
					result.PoseCurveTypes = data.Slice(pos, (int)cLen);
					pos += (int)cLen; hasCurveTypes = true;
					break;
				case 6 when wire == 2:
					if (hasCurveParams || !TryReadVarint32(data, ref pos, out uint pLen) || pLen > (uint)(data.Length - pos) || (pLen & 3) != 0) return false;
					result.PoseCurveParams = MemoryMarshal.Cast<byte, float>(data.Slice(pos, (int)pLen));
					pos += (int)pLen; hasCurveParams = true;
					break;
				case 7 when wire == 2:
					if (!TryReadVarint32(data, ref pos, out uint mLen) || mLen > (uint)(data.Length - pos)) return false;
					messages.Add((pos, (int)mLen));
					pos += (int)mLen;
					break;
				case 8 when wire == 1:
					if (data.Length - pos < 8) return false;
					result.Duration = BinaryPrimitives.ReadDoubleLittleEndian(data.Slice(pos, 8));
					pos += 8;
					break;
				default:
					return false;
			}
		}
		return true;
	}
	private static bool TryValidateEffectDeform(ReadOnlySpan<byte> data, int expectedIndex, out bool valid)
	{
		valid = false;
		SpineTimelineKind kind = SpineTimelineKind.Unspecified;
		int index = 0;
		int deformSlot = 0;
		bool hasAttachment = false;
		bool hasTimes = false;
		int pos = 0;
		while (pos < data.Length)
		{
			if (!TryReadVarint32(data, ref pos, out uint tag)) return false;
			uint field = tag >> 3, wire = tag & 7;
			switch (field)
			{
				case 1 when wire == 0:
					if (!TryReadVarint32(data, ref pos, out uint k)) return false;
					kind = (SpineTimelineKind)k;
					break;
				case 2 when wire == 0:
					if (!TryReadVarint32(data, ref pos, out uint idx)) return false;
					index = unchecked((int)idx);
					break;
				case 3 when wire == 2:
					if (!TryReadVarint32(data, ref pos, out uint tLen) || tLen > (uint)(data.Length - pos) || (tLen & 3) != 0) return false;
					if (tLen != 0) hasTimes = true;
					pos += (int)tLen;
					break;
				case 3 when wire == 5:
					if (data.Length - pos < 4) return false;
					hasTimes = true;
					pos += 4;
					break;
				case 11 when wire == 0:
					if (!TryReadVarint32(data, ref pos, out uint slot)) return false;
					deformSlot = unchecked((int)slot);
					break;
				case 12 when wire == 2:
					if (!TryReadVarint32(data, ref pos, out uint aLen) || aLen > (uint)(data.Length - pos)) return false;
					hasAttachment = aLen > 0;
					pos += (int)aLen;
					break;
				default:
					return false;
			}
		}
		valid = kind == SpineTimelineKind.Deform && index == expectedIndex && index >= 0 && deformSlot >= 0 && hasAttachment && !hasTimes;
		return true;
	}
	private static SpineAnimation ParseAnimationSpan(ReadOnlySpan<byte> span)
	{
		var animation = SpineAnimation.Parser.ParseFrom(span);
		if (animation.FormatVersion != 2) throw new InvalidDataException("Unsupported spine animation format version: " + animation.FormatVersion);
		if (animation.Entries.Count % 4 != 0) throw new InvalidDataException("Spine animation entries must hold four values per timeline.");
		return animation;
	}
	public BattleAnimKitController CreateUnitSkin(int skinId, RuntimeMasterData master, eAnimKitType type)
		=> CreateUnitSkin(skinId, master, type, 0);
	public BattleAnimKitController CreateUnitSkin(int skinId, RuntimeMasterData master, eAnimKitType type, int prefabSkinId)
	{
		if (type is not (eAnimKitType.SD_NORMAL or eAnimKitType.SD_NORMAL_BOUND or eAnimKitType.SD_SHADOW_BOUND)) throw new NotSupportedException("Unprepared unit animation type: " + type);
		// The resource set uses the prefab override for SkinId, but derives UnitId from
		// the original skin. Base/common/battle animations and MotionType keep that unit identity.
		int resourceSkinId = prefabSkinId != 0 ? prefabSkinId : skinId;
		int unitId = UnitUtility.SkinIdToUnitId(skinId);
		int motion = master.Manager.masterUnitData.Get(unitId)?.MotionType ?? 0;
		string skeletonKey = UnitUtility.GetSpineCharaBaseAnimationNumber(unitId).ToString("D6");
		var bundles = new List<string>();
		if (!UnitUtility.JudgeIsGuest(unitId))
		{
			int common = motion != 0 ? motion : !UnitUtility.IsEnemyUnit(unitId) ? unitId : -1;
			if (common != -1) bundles.Add($"spine_{common:D2}_common_battle.cysp.unity3d");
		}
		bundles.Add($"spine_{unitId:D6}_battle.cysp.unity3d");
		string resourceKind = type == eAnimKitType.SD_SHADOW_BOUND ? "sdshadow" : "sdnormal";
		var input = Unit(skeletonKey, $"spine_{resourceKind}_{resourceSkinId:D6}.unity3d", bundles);
		BattleAnimKitController controller = CreateController(input, resourceSkinId, unitId, motion, type);
		var loaded = new HashSet<(int, int)> { ((int)eAnimKitBinaryAnimationId.BATTLE, unitId) };
		if (bundles.Count == 2) loaded.Add(((int)eAnimKitBinaryAnimationId.COMMON_BATTLE, motion != 0 ? motion : unitId));
		unitAnimations.Add(controller, loaded);
		return controller;
	}
	public static void RequireUnitAnimation(object owner, int type, int index)
	{
		if (owner is not BattleAnimKitController controller || !unitAnimations.TryGetValue(controller, out var loaded))
			throw new InvalidDataException("Animation bundle was not prepared for this actual controller: " + type + ":" + index);
		// The original animation loader returns before resource
		// lookup for index -1, including COMMON_BATTLE of motionless enemy units.
		if (index == -1) return;
		if (!loaded.Contains((type, index)))
			throw new InvalidDataException("Animation bundle was not prepared for this actual controller: " + type + ":" + index);
		// The extracted CYSP bundle was read in original common/battle order at creation,
		// with first-loaded names and Native partial-read failure retained. Re-loading
		// that same named bundle has no new animation names to append.
	}
	private static BattleAnimKitController CreateController((SkeletonData Data, SpineMix Mix) input, int skinId, int unitId, int motion, eAnimKitType spineType)
	{
		// Supplies skeleton component data and state; mesh instructions and buffers are outside this producer.
		BattleAnimKitController controller = (BattleAnimKitController)RuntimeHelpers.GetUninitializedObject(typeof(BattleAnimKitController));
		setCtrlSeparatorSlots(controller, new List<Slot>());
		setCtrlSeparatorSlotNames(controller, Array.Empty<string>());
		setCtrlDefaultAttachmentDic(controller, new Dictionary<Skin.AttachmentKeyTuple, Attachment>());
		setCtrlDefaultSkin(controller, input.Data.DefaultSkin);
		setCtrlChildObjectShader(controller, Array.Empty<Shader>());
		setCtrlColorShader(controller, new ColorShader());
		setCtrlAnimeName(controller, "");
		setCtrlUnitId(controller, unitId); setCtrlMotionType(controller, motion);
		setCtrlSkinId(controller, skinId); setCtrlSpineType(controller, spineType);
		setCtrlTimeScaleMain(controller, 1f); setCtrlTimeScaleForEffect(controller, 1f);
		controller.timeScale = 1f;
		controller.skeleton = new Skeleton(input.Data);
		var stateData = new AnimationStateData(input.Data);
		setStateDataDefaultMix(stateData, input.Mix.DefaultMix);
		foreach (var entry in input.Mix.Entries) stateData.SetMix(entry.From, entry.To, entry.Duration);
		controller.state = new global::OpenPCR.AnimKit.AnimationState(stateData);
		controller.valid = true;
		controller.skeleton.UpdateWorldTransform();
		callCtrlEntryCallBack(controller);
		return controller;
	}

	/// <summary>Lifetime-only effect projection: ordered properties, mixing and completion, without geometry production.</summary>
	public BattleAnimKitController CreateEffect(int skillId, int index)
	{
		string bundle = $"spine_skilleffect_{skillId:D6}_{index:D2}.unity3d";
		var mix = Mix(bundle, 4, 4);
		var data = new SkeletonData();
		bool projectedDeform = false;
		var animations = getSkeletonAnimations(data);
		foreach (var (name, blob) in Animations(bundle))
		{
			using var buffer = new PooledBufferWriter();
			UnpackToBuffer(blob, buffer);
			var span = buffer.WrittenSpan;
			ExposedList<Timeline> timelines; double duration;
			if (TryReadPackedSpineAnimation(span, messageSlices, out var packed))
			{
				if (packed.FormatVersion != 2) throw new InvalidDataException("Unsupported spine animation format version: " + packed.FormatVersion);
				if ((packed.Entries.Length & 3) != 0) throw new InvalidDataException("Spine animation entries must hold four values per timeline.");
				if (packed.PoseFrames.Length != 0 || packed.PoseCurveTypes.Length != 0 || packed.PoseCurveParams.Length != 0) throw new InvalidDataException("Effect animation carries pose frames: " + bundle);
				var entries = packed.Entries;
				timelines = new ExposedList<Timeline>(entries.Length >> 2); int message = 0;
				for (int e = 0; e < entries.Length; e += 4)
				{
					var kind = (SpineTimelineKind)entries[e]; int property = entries[e + 1];
					if (entries[e + 2] != 0) throw new InvalidDataException("Effect timeline identities carry no frames.");
					switch ((SpineTimelineStorage)entries[e + 3])
					{
						case SpineTimelineStorage.Message when kind == SpineTimelineKind.Deform:
							{
								if (mix.DefaultMix != 0 || mix.Entries.Any(entry => entry.Duration != 0))
									throw new NotSupportedException("Effect deform with mixing requires actual attachment/property identity input: " + bundle);
								if (message >= messageSlices.Count) throw new InvalidDataException("Effect animation message timelines are short.");
								var slice = messageSlices[message++];
								var deformSlice = span.Slice(slice.Offset, slice.Length);
								bool deformValid;
								if (!TryValidateEffectDeform(deformSlice, property, out deformValid))
								{
									var deform = SpineTimeline.Parser.ParseFrom(deformSlice);
									deformValid = deform.Kind == SpineTimelineKind.Deform && deform.Index == property && deform.Index >= 0 && deform.DeformSlot >= 0 && !string.IsNullOrEmpty(deform.DeformAttachment) && deform.Times.Count == 0;
								}
								if (!deformValid) throw new InvalidDataException("Invalid authored effect Deform identity.");
								// With no mixing or events, render-only effect timelines cannot affect duration or completion.
								projectedDeform = true;
								break;
							}
						case SpineTimelineStorage.Identity:
							timelines.Add(SharedPropertyOnly(EffectPropertyId(kind, property)));
							break;
						default: throw new InvalidDataException("Unknown effect timeline storage.");
					}
				}
				if (message != messageSlices.Count) throw new InvalidDataException("Effect animation has trailing message timelines.");
				duration = packed.Duration;
			}
			else
			{
				var animation = ParseAnimationSpan(span); var entries = animation.Entries;
				if (animation.PoseFrames.Count != 0 || animation.PoseCurveTypes.Length != 0 || animation.PoseCurveParams.Count != 0) throw new InvalidDataException("Effect animation carries pose frames: " + bundle);
				timelines = new ExposedList<Timeline>(entries.Count >> 2); int message = 0;
				for (int e = 0; e < entries.Count; e += 4)
				{
					var kind = (SpineTimelineKind)entries[e]; int property = entries[e + 1];
					if (entries[e + 2] != 0) throw new InvalidDataException("Effect timeline identities carry no frames.");
					switch ((SpineTimelineStorage)entries[e + 3])
					{
						case SpineTimelineStorage.Message when kind == SpineTimelineKind.Deform:
							{
								if (mix.DefaultMix != 0 || mix.Entries.Any(entry => entry.Duration != 0))
									throw new NotSupportedException("Effect deform with mixing requires actual attachment/property identity input: " + bundle);
								if (message >= animation.MessageEntries.Count) throw new InvalidDataException("Effect animation message timelines are short.");
								var deform = SpineTimeline.Parser.ParseFrom(animation.MessageEntries[message++]);
								if (deform.Kind != SpineTimelineKind.Deform || deform.Index != property || deform.Index < 0 || deform.DeformSlot < 0 || string.IsNullOrEmpty(deform.DeformAttachment) || deform.Times.Count != 0)
									throw new InvalidDataException("Invalid authored effect Deform identity.");
								projectedDeform = true;
								break;
							}
						case SpineTimelineStorage.Identity:
							timelines.Add(SharedPropertyOnly(EffectPropertyId(kind, property)));
							break;
						default: throw new InvalidDataException("Unknown effect timeline storage.");
					}
				}
				if (message != animation.MessageEntries.Count) throw new InvalidDataException("Effect animation has trailing message timelines.");
				duration = animation.Duration;
			}
			animations.Add(name, new Animation(name, timelines, (float)duration));
		}
		if (animations.Count == 0) throw new InvalidDataException("Missing independent effect animation input: " + bundle);
		BattleAnimKitController controller = CreateController((data, mix), skillId, skillId, 0, eAnimKitType.SKILL_EFFECT);
		if (projectedDeform) zeroMixRenderEffects.Add(controller, new object());
		return controller;
	}
	private static int EffectPropertyId(SpineTimelineKind kind, int property)
	{
		int type = kind switch
		{
			SpineTimelineKind.Rotate => 0,
			SpineTimelineKind.Translate => 1,
			SpineTimelineKind.Scale => 2,
			SpineTimelineKind.Shear => 3,
			SpineTimelineKind.Attachment => 4,
			SpineTimelineKind.Color => 5,
			SpineTimelineKind.Event => 7,
			SpineTimelineKind.DrawOrder => 8,
			SpineTimelineKind.IkConstraint => 9,
			SpineTimelineKind.TransformConstraint => 10,
			SpineTimelineKind.PathConstraintPosition => 11,
			SpineTimelineKind.PathConstraintSpacing => 12,
			SpineTimelineKind.PathConstraintMix => 13,
			SpineTimelineKind.TwoColor => 14,
			_ => throw new InvalidDataException("Unknown effect timeline identity.")
		};
		return (type << 24) + property;
	}

	public BattleAnimKitController CreateMode(int skinId, RuntimeMasterData master, eAnimKitType type)
	{
		string kind = type == eAnimKitType.SD_SHADOW_MODE_CHANGE ? "sdshadowmodechange" : "sdmodechange";
		string bundle = $"spine_{kind}_{skinId:D6}_1.unity3d";
		string key = "mode|" + bundle;
		if (!cache.TryGetValue(key, out var input))
		{
			var raw = Setup(2, bundle);
			var mix = Mix(bundle, 3, 3);
			var keep = LogicPose(raw, logicBones);
			var data = ReadSetup(raw, keep);
			var animations = getSkeletonAnimations(data);
			bool found = false;
			foreach (var (name, blob) in Animations(bundle))
			{
				found = true;
				var (timelines, duration) = ReadAnimationBlob(blob, data, keep);
				animations.Add(name, new Animation(name, timelines, duration));
			}
			if (!found) throw new InvalidDataException("Missing mode animation timelines: " + bundle);
			input = (data, mix); cache.Add(key, input);
		}
		int unitId = UnitUtility.SkinIdToUnitId(skinId);
		return CreateController(input, skinId, unitId, master.Manager.masterUnitData.Get(unitId)?.MotionType ?? 0, type);
	}
	private (SkeletonData Data, SpineMix Mix) Unit(string skeletonKey, string assetBundle, IReadOnlyList<string> bundles)
	{
		string key = skeletonKey + "|" + assetBundle + "|" + string.Join('|', bundles);
		if (cache.TryGetValue(key, out var previous)) return previous;
		var raw = Setup(1, skeletonKey);
		if (raw.CyspBodyCount != 1) throw new NotSupportedException("Embedded skeleton animations are outside the extracted input contract.");
		var mix = Mix(assetBundle, 1, 2);
		var keep = LogicPose(raw, logicBones);
		var data = ReadSetup(raw, keep);
		var animations = getSkeletonAnimations(data);
		foreach (string bundle in bundles)
		{
			bool found = false;
			foreach (var (name, blob) in Animations(bundle))
			{
				found = true;
				ExposedList<Timeline> timelines; float duration;
				try { (timelines, duration) = ReadAnimationBlob(blob, data, keep); }
				catch (AnimationInputReadException) { break; } // Native AddAnimationCysp owns this failure, retains earlier entries and aborts this bundle.
				if (!animations.ContainsKey(name)) animations.Add(name, new Animation(name, timelines, duration));
			}
			if (!found) throw new InvalidDataException("Missing cysp animations: " + bundle);
		}
		cache.Add(key, (data, mix)); return (data, mix);
	}
	private (ExposedList<Timeline> Timelines, float Duration) ReadAnimationBlob(byte[] blob, SkeletonData data, (bool[] Bones, bool[] Slots) keep)
	{
		using var buffer = new PooledBufferWriter();
		UnpackToBuffer(blob, buffer);
		var span = buffer.WrittenSpan;
		if (TryReadPackedSpineAnimation(span, messageSlices, out var packed))
		{
			if (packed.FormatVersion != 2) throw new InvalidDataException("Unsupported spine animation format version: " + packed.FormatVersion);
			if ((packed.Entries.Length & 3) != 0) throw new InvalidDataException("Spine animation entries must hold four values per timeline.");
			return (ReadPackedTimelines(span, packed, messageSlices, data, keep), (float)packed.Duration);
		}
		var animation = ParseAnimationSpan(span);
		return (ReadTimelines(animation, data, keep), (float)animation.Duration);
	}
	// Preserve setup values and indices for the whole skeleton. A runtime reader must be able to
	// distinguish a pruned pose from a retained bone or attachment that happens to have no keyframes.
	private sealed class RenderBoneData(int index, string name, BoneData? parent) : BoneData(index, name, parent), IPrunedPoseData;
	private sealed class RenderSlotData(int index, string name, BoneData bone) : SlotData(index, name, bone), IPrunedPoseData;

	private static SkeletonData ReadSetup(SkeletonSetup raw, (bool[] Bones, bool[] Slots) keep)
	{
		var data = new SkeletonData(); var bones = getSkeletonBones(data);
		foreach (var input in raw.Bones)
		{
			var parent = bones.Count == 0 ? null : bones.Items[input.Parent];
			var bone = keep.Bones[bones.Count] ? new BoneData(bones.Count, input.Name, parent)
				: new RenderBoneData(bones.Count, input.Name, parent);
			setBoneRotation(bone, input.Rotation); setBoneX(bone, input.X * 0.5f); setBoneY(bone, input.Y * 0.5f);
			setBoneScaleX(bone, input.ScaleX); setBoneScaleY(bone, input.ScaleY);
			setBoneShearX(bone, input.ShearX); setBoneShearY(bone, input.ShearY); setBoneLength(bone, input.Length * 0.5f);
			// Authored binary stores an index into the original parser table, not enum bits.
			int transformIndex = input.TransformMode;
			if ((uint)transformIndex >= (uint)SkeletonBinary.TransformModeValues.Length) throw new InvalidDataException("Invalid serialized animation transform mode: " + transformIndex);
			setBoneTransformMode(bone, SkeletonBinary.TransformModeValues[transformIndex]); bones.Add(bone);
		}
		var slots = getSkeletonSlots(data);
		foreach (var input in raw.Slots)
		{
			var slot = keep.Slots[slots.Count] ? new SlotData(slots.Count, input.Name, bones.Items[input.Bone])
				: new RenderSlotData(slots.Count, input.Name, bones.Items[input.Bone]);
			setSlotAttachmentName(slot, input.HasAttachmentName ? input.AttachmentName : null); slots.Add(slot);
		}
		foreach (var input in raw.Constraints)
		{
			if (input.KindCase == SpineConstraint.KindOneofCase.Transform)
			{
				var constraint = new TransformConstraintData(input.Name); var t = input.Transform;
				Constraint(constraint, input, bones.Items[input.Target], bones);
				Field(constraint, "local", t.Local); Field(constraint, "relative", t.Relative);
				Field(constraint, "offsetRotation", t.OffsetRotation); Field(constraint, "offsetX", t.OffsetX * 0.5f); Field(constraint, "offsetY", t.OffsetY * 0.5f);
				Field(constraint, "offsetScaleX", t.OffsetScaleX); Field(constraint, "offsetScaleY", t.OffsetScaleY); Field(constraint, "offsetShearY", t.OffsetShearY);
				Field(constraint, "rotateMix", t.RotateMix); Field(constraint, "translateMix", t.TranslateMix); Field(constraint, "scaleMix", t.ScaleMix); Field(constraint, "shearMix", t.ShearMix);
				getSkeletonTransformConstraints(data).Add(constraint);
			}
			else if (input.KindCase == SpineConstraint.KindOneofCase.Path)
			{
				var constraint = new PathConstraintData(input.Name); var p = input.Path;
				Constraint(constraint, input, slots.Items[input.Target], bones);
				Field(constraint, "positionMode", p.PositionMode); Field(constraint, "spacingMode", p.SpacingMode); Field(constraint, "rotateMode", p.RotateMode);
				Field(constraint, "offsetRotation", p.OffsetRotation);
				Field(constraint, "position", p.Position * (p.PositionMode == 0 ? 0.5f : 1f)); Field(constraint, "spacing", p.Spacing * (p.SpacingMode <= 1 ? 0.5f : 1f));
				Field(constraint, "rotateMix", p.RotateMix); Field(constraint, "translateMix", p.TranslateMix);
				getSkeletonPathConstraints(data).Add(constraint);
			}
			else throw new NotSupportedException("Unrepresented animation constraint " + input.KindCase);
		}
		var skins = getSkeletonSkins(data);
		foreach (var input in Skins(raw))
		{
			var skin = new Skin(input.Name);
			foreach (var slot in input.Slots)
				foreach (var item in slot.Attachments)
				{
					string name = item.Name;
					Attachment attachment = item.Type switch
					{
						SpineAttachmentType.Path => new PathAttachment(name),
						SpineAttachmentType.BoundingBox => new BoundingBoxAttachment(name),
						SpineAttachmentType.Mesh or SpineAttachmentType.LinkedMesh or SpineAttachmentType.Clipping => new VertexAttachment(name),
						SpineAttachmentType.Region or SpineAttachmentType.Point => new RenderAttachment(name),
						_ => throw new InvalidDataException("Unrepresented attachment " + item.Type)
					};
					if (attachment is VertexAttachment vertex && (attachment is BoundingBoxAttachment or PathAttachment))
					{
						int[]? weights = null;
						if (item.Weighted)
						{
							var srcBones = item.Bones;
							weights = new int[srcBones.Count];
							for (int i = 0; i < weights.Length; i++) weights[i] = srcBones[i];
						}
						setVertexBones(vertex, weights);
						setVertexWorldLength(vertex, item.VertexCount << 1);
						var srcVerts = item.Vertices;
						var verts = new float[srcVerts.Count];
						if (weights is not null)
							for (int i = 0; i < verts.Length; i++) verts[i] = srcVerts[i] * (i % 3 == 2 ? 1f : 0.5f);
						else
							for (int i = 0; i < verts.Length; i++) verts[i] = srcVerts[i] * 0.5f;
						setVertexVertices(vertex, verts);
					}
					if (attachment is PathAttachment path)
					{
						setPathClosed(path, item.Closed); setPathConstantSpeed(path, item.ConstantSpeed);
						var srcLengths = item.Lengths;
						var lengths = new float[srcLengths.Count];
						for (int i = 0; i < lengths.Length; i++) lengths[i] = srcLengths[i] * 0.5f;
						setPathLengths(path, lengths);
					}
					skin.AddAttachment(slot.SlotIndex, item.Key, attachment);
				}
			skins.Add(skin); if (skins.Count == 1 && raw.DefaultSkin is not null) data.DefaultSkin = skin;
		}
		return data;
	}
	/// <summary>The default skin when present, then the named skins: the order of <c>SkeletonData.Skins</c>.</summary>
	private static IEnumerable<SpineSkin> Skins(SkeletonSetup raw) => raw.DefaultSkin is null ? raw.NamedSkins : raw.NamedSkins.Prepend(raw.DefaultSkin);
	private static void Constraint(object constraint, SpineConstraint input, object target, ExposedList<BoneData> bones)
	{
		RuntimeBinding.Set(constraint, "order", input.Order);
		var list = (ExposedList<BoneData>)RuntimeBinding.Get(constraint, "bones")!;
		foreach (int index in input.Bones) list.Add(bones.Items[index]);
		RuntimeBinding.Set(constraint, "target", target);
	}
	private static void Field(object constraint, string name, object value)
	{
		var target = constraint.GetType().GetField(name, RuntimeBinding.Members) ?? throw new InvalidDataException("Unrepresented constraint field " + name);
		target.SetValue(constraint, target.FieldType.IsEnum ? Enum.ToObject(target.FieldType, value) : value);
	}
	/// <summary>
	/// Keep named bones, bones used by constraints or collision, path attachments and their ancestors.
	/// Path constraints and their deform timelines need the current slot attachment. Other slots only drive rendering.
	/// </summary>
	private static (bool[] Bones, bool[] Slots) LogicPose(SkeletonSetup raw, IReadOnlySet<string> names)
	{
		var keep = new bool[raw.Bones.Count];
		for (int i = 0; i < keep.Length; i++)
		{
			string name = raw.Bones[i].Name;
			keep[i] = name is "Center" or "State" or "CenterForDamageNum" || names.Contains(name) || IsPartsBone(name);
		}
		var keepSlots = new bool[raw.Slots.Count];
		int SlotBone(int slot) => raw.Slots[slot].Bone;
		var pathSlots = new HashSet<int>();
		foreach (var constraint in raw.Constraints)
		{
			foreach (int index in constraint.Bones) keep[index] = true;
			int target = constraint.Target;
			if (constraint.KindCase == SpineConstraint.KindOneofCase.Transform) keep[target] = true;
			else { keep[SlotBone(target)] = true; pathSlots.Add(target); keepSlots[target] = true; }
		}
		foreach (var skin in Skins(raw))
			foreach (var slot in skin.Slots)
				foreach (var item in slot.Attachments)
				{
					int index = slot.SlotIndex;
					if (item.Type == SpineAttachmentType.BoundingBox || item.Type == SpineAttachmentType.Path && pathSlots.Contains(index))
					{
						keep[SlotBone(index)] = true;
						if (item.Weighted)
							for (int i = 0, length = item.Bones.Count; i < length;)
								for (int n = item.Bones[i++]; n > 0; n--) keep[item.Bones[i++]] = true;
					}
				}
		for (int i = keep.Length - 1; i > 0; i--)
			if (keep[i])
			{
				int parent = raw.Bones[i].Parent;
				if ((uint)parent >= (uint)i) throw new InvalidDataException("animation bones must follow their parents.");
				keep[parent] = true;
			}
		return (keep, keepSlots);
	}
	/// <summary>PartsData.Initialize reads <c>Center_{Index:D2}</c> and <c>State_{Index:D2}</c>.</summary>
	private static bool IsPartsBone(string name)
	{
		int start = name.StartsWith("Center_", StringComparison.Ordinal) ? 7 : name.StartsWith("State_", StringComparison.Ordinal) ? 6 : -1;
		if (start < 0 || name.Length - start < 2) return false;
		for (int i = start; i < name.Length; i++) if (name[i] is < '0' or > '9') return false;
		return true;
	}
	/// <summary>
	/// Timelines of one <c>SpineAnimation</c>. POSE entries read their frames from the columns, and only for bones a
	/// battle reader reaches; the rest keep their kind, index and frame count. MESSAGE entries are parsed only when built.
	/// </summary>
	private static int RenderPropertyId(SpineTimelineKind kind, int index, int count)
	{
		if (count <= 0) throw new ArgumentException("frameCount must be > 0: " + count, "frameCount");
		int type = kind switch
		{
			SpineTimelineKind.Rotate => 0,
			SpineTimelineKind.Translate => 1,
			SpineTimelineKind.Scale => 2,
			SpineTimelineKind.Shear => 3,
			SpineTimelineKind.Color => 5,
			SpineTimelineKind.TwoColor => 14,
			_ => throw new InvalidDataException("Unknown render timeline kind: " + kind)
		};
		return (type << 24) + index;
	}
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static ExposedList<Timeline> ReadPackedTimelines(ReadOnlySpan<byte> rawData, PackedSpineAnimation animation, List<(int Offset, int Length)> messages, SkeletonData data, (bool[] Bones, bool[] Slots) keep)
	{
		var entries = animation.Entries; var frames = animation.PoseFrames; var curveTypes = animation.PoseCurveTypes; var parameters = animation.PoseCurveParams;
		int frame = 0, curve = 0, parameter = 0, message = 0;
		var result = new ExposedList<Timeline>(entries.Length >> 2);
		for (int e = 0; e < entries.Length; e += 4)
		{
			var kind = (SpineTimelineKind)entries[e]; int index = entries[e + 1], count = entries[e + 2];
			if (count < 0) throw new InvalidDataException("Spine animation entry has a negative frame count.");
			switch ((SpineTimelineStorage)entries[e + 3])
			{
				case SpineTimelineStorage.Pose:
					{
						int width = kind switch { SpineTimelineKind.Rotate => 1, SpineTimelineKind.Translate or SpineTimelineKind.Scale or SpineTimelineKind.Shear => 2, _ => throw new InvalidDataException("Spine animation pose entry has a non-pose kind.") };
						int floats = count * (1 + width);
						if (count == 0 || frame + floats > frames.Length || curve + count - 1 > curveTypes.Length) throw new InvalidDataException("Spine animation pose columns are short.");
						int curves = 0;
						for (int i = 0; i < count - 1; i++) { byte c = curveTypes[curve + i]; if (c == 2) curves++; else if (c > 2) throw new InvalidDataException("Unknown animation curve " + c); }
						if (parameter + curves * 4 > parameters.Length) throw new InvalidDataException("Spine animation curve parameters are short.");
						if (!keep.Bones[index])
							result.Add(SharedPropertyOnly(RenderPropertyId(kind, index, count)));
						else
						{
							float scale = kind == SpineTimelineKind.Translate ? 0.5f : 1f;
							CurveTimeline timeline = kind switch
							{
								SpineTimelineKind.Rotate => new RotateTimeline(count, index),
								SpineTimelineKind.Translate => new TranslateTimeline(count, index),
								SpineTimelineKind.Scale => new ScaleTimeline(count, index),
								_ => new ShearTimeline(count, index),
							};
							for (int i = 0, o = frame, p = parameter; i < count; i++, o += 1 + width)
							{
								if (timeline is RotateTimeline rotate) rotate.SetFrame(i, frames[o], frames[o + 1] * scale);
								else ((TranslateTimeline)timeline).SetFrame(i, frames[o], frames[o + 1] * scale, frames[o + 2] * scale);
								if (i < count - 1)
								{
									byte c = curveTypes[curve + i];
									if (c == 1) timeline.SetStepped(i);
									else if (c == 2) { timeline.SetCurve(i, parameters[p], parameters[p + 1], parameters[p + 2], parameters[p + 3]); p += 4; }
								}
							}
							result.Add(timeline);
						}
						frame += floats; curve += count - 1; parameter += curves * 4;
						break;
					}
				case SpineTimelineStorage.Identity:
					result.Add(kind switch
					{
						SpineTimelineKind.Color when count > 0 => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Color, index, count)),
						SpineTimelineKind.TwoColor when count > 0 => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.TwoColor, index, count)),
						SpineTimelineKind.DrawOrder => SharedRenderDrawOrder(count),
						_ => throw new InvalidDataException("Spine animation identity entry has an unsupported kind."),
					});
					break;
				case SpineTimelineStorage.Message:
					{
						if (message >= messages.Count) throw new InvalidDataException("Spine animation message timelines are short.");
						var slice = messages[message++];
						if (kind == SpineTimelineKind.Attachment && !keep.Slots[index]) { result.Add(SharedRenderAttachments(count, index)); break; }
						var input = SpineTimeline.Parser.ParseFrom(rawData.Slice(slice.Offset, slice.Length));
						if (input.Kind != kind || input.Index != index || input.Times.Count != count) throw new InvalidDataException("Spine animation message timeline disagrees with its entry.");
						result.Add(BuildTimeline(input, data, keep));
						break;
					}
				default: throw new InvalidDataException("Unknown spine timeline storage.");
			}
		}
		if (frame != frames.Length || curve != curveTypes.Length || parameter != parameters.Length || message != messages.Count) throw new InvalidDataException("Spine animation columns have trailing data.");
		return result;
	}
	private static ExposedList<Timeline> ReadTimelines(SpineAnimation animation, SkeletonData data, (bool[] Bones, bool[] Slots) keep)
	{
		var entries = animation.Entries; var frames = animation.PoseFrames; var curveTypes = animation.PoseCurveTypes.Span; var parameters = animation.PoseCurveParams;
		int frame = 0, curve = 0, parameter = 0, message = 0;
		var result = new ExposedList<Timeline>(entries.Count >> 2);
		for (int e = 0; e < entries.Count; e += 4)
		{
			var kind = (SpineTimelineKind)entries[e]; int index = entries[e + 1], count = entries[e + 2];
			if (count < 0) throw new InvalidDataException("Spine animation entry has a negative frame count.");
			switch ((SpineTimelineStorage)entries[e + 3])
			{
				case SpineTimelineStorage.Pose:
					{
						int width = kind switch { SpineTimelineKind.Rotate => 1, SpineTimelineKind.Translate or SpineTimelineKind.Scale or SpineTimelineKind.Shear => 2, _ => throw new InvalidDataException("Spine animation pose entry has a non-pose kind.") };
						int floats = count * (1 + width);
						if (count == 0 || frame + floats > frames.Count || curve + count - 1 > curveTypes.Length) throw new InvalidDataException("Spine animation pose columns are short.");
						int curves = 0;
						for (int i = 0; i < count - 1; i++) { byte c = curveTypes[curve + i]; if (c == 2) curves++; else if (c > 2) throw new InvalidDataException("Unknown animation curve " + c); }
						if (parameter + curves * 4 > parameters.Count) throw new InvalidDataException("Spine animation curve parameters are short.");
						// Timelines of bones no battle reader reaches keep only their identity, like the other render-only timelines.
						if (!keep.Bones[index])
							result.Add(SharedPropertyOnly(RenderPropertyId(kind, index, count)));
						else
						{
							// Scale and Shear derive from TranslateTimeline and are written as two-value frames with scale 1.
							float scale = kind == SpineTimelineKind.Translate ? 0.5f : 1f;
							CurveTimeline timeline = kind switch
							{
								SpineTimelineKind.Rotate => new RotateTimeline(count, index),
								SpineTimelineKind.Translate => new TranslateTimeline(count, index),
								SpineTimelineKind.Scale => new ScaleTimeline(count, index),
								_ => new ShearTimeline(count, index),
							};
							for (int i = 0, o = frame, p = parameter; i < count; i++, o += 1 + width)
							{
								if (timeline is RotateTimeline rotate) rotate.SetFrame(i, frames[o], frames[o + 1] * scale);
								else ((TranslateTimeline)timeline).SetFrame(i, frames[o], frames[o + 1] * scale, frames[o + 2] * scale);
								if (i < count - 1)
								{
									byte c = curveTypes[curve + i];
									if (c == 1) timeline.SetStepped(i);
									else if (c == 2) { timeline.SetCurve(i, parameters[p], parameters[p + 1], parameters[p + 2], parameters[p + 3]); p += 4; }
								}
							}
							result.Add(timeline);
						}
						frame += floats; curve += count - 1; parameter += curves * 4;
						break;
					}
				case SpineTimelineStorage.Identity:
					result.Add(kind switch
					{
						SpineTimelineKind.Color when count > 0 => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Color, index, count)),
						SpineTimelineKind.TwoColor when count > 0 => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.TwoColor, index, count)),
						SpineTimelineKind.DrawOrder => SharedRenderDrawOrder(count),
						_ => throw new InvalidDataException("Spine animation identity entry has an unsupported kind."),
					});
					break;
				case SpineTimelineStorage.Message:
					{
						if (message >= animation.MessageEntries.Count) throw new InvalidDataException("Spine animation message timelines are short.");
						var bytes = animation.MessageEntries[message++];
						if (kind == SpineTimelineKind.Attachment && !keep.Slots[index]) { result.Add(SharedRenderAttachments(count, index)); break; }
						var input = SpineTimeline.Parser.ParseFrom(bytes);
						if (input.Kind != kind || input.Index != index || input.Times.Count != count) throw new InvalidDataException("Spine animation message timeline disagrees with its entry.");
						result.Add(BuildTimeline(input, data, keep));
						break;
					}
				default: throw new InvalidDataException("Unknown spine timeline storage.");
			}
		}
		if (frame != frames.Count || curve != curveTypes.Length || parameter != parameters.Count || message != animation.MessageEntries.Count) throw new InvalidDataException("Spine animation columns have trailing data.");
		return result;
	}
	private static Timeline BuildTimeline(SpineTimeline input, SkeletonData data, (bool[] Bones, bool[] Slots) keep)
	{
		var kind = input.Kind; int count = input.Times.Count, index = input.Index;
		// Timelines of bones and slot attachments no battle reader reaches keep only their identity, like the other render-only timelines.
		bool render = kind is SpineTimelineKind.Rotate or SpineTimelineKind.Translate or SpineTimelineKind.Scale or SpineTimelineKind.Shear ? !keep.Bones[index] : kind == SpineTimelineKind.Attachment && !keep.Slots[index];
		Timeline timeline = kind switch
		{
			SpineTimelineKind.Rotate when render => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Rotate, index, count)),
			SpineTimelineKind.Translate when render => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Translate, index, count)),
			SpineTimelineKind.Scale when render => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Scale, index, count)),
			SpineTimelineKind.Shear when render => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Shear, index, count)),
			SpineTimelineKind.Attachment when render => SharedRenderAttachments(count, index),
			SpineTimelineKind.Rotate => new RotateTimeline(count, index),
			SpineTimelineKind.Translate => new TranslateTimeline(count, index),
			SpineTimelineKind.Scale => new ScaleTimeline(count, index),
			SpineTimelineKind.Shear => new ShearTimeline(count, index),
			SpineTimelineKind.Attachment => new AttachmentTimeline(count, index),
			SpineTimelineKind.TransformConstraint => new TransformConstraintTimeline(count, index),
			SpineTimelineKind.PathConstraintPosition => new PathConstraintPositionTimeline(count, index),
			SpineTimelineKind.PathConstraintSpacing => new PathConstraintSpacingTimeline(count, index),
			SpineTimelineKind.PathConstraintMix => new PathConstraintMixTimeline(count, index),
			SpineTimelineKind.Color => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.Color, index, count)),
			SpineTimelineKind.TwoColor => SharedPropertyOnly(RenderPropertyId(SpineTimelineKind.TwoColor, index, count)),
			SpineTimelineKind.DrawOrder => SharedRenderDrawOrder(count),
			SpineTimelineKind.Event => new UnsubscribedEvents(input.Times),
			SpineTimelineKind.Deform => Deform(index, input.DeformSlot, input.DeformAttachment, count, data, keep.Slots),
			_ => throw new NotSupportedException("Unrepresented animation timeline " + kind)
		};
		if (timeline is not PropertyOnly && timeline is not UnsubscribedEvents && timeline is not RenderAttachments && timeline is not RenderDrawOrder)
		{
			float scale = kind == SpineTimelineKind.Translate ? 0.5f : 1f;
			if (kind is SpineTimelineKind.PathConstraintPosition or SpineTimelineKind.PathConstraintSpacing)
			{
				var constraint = ((ExposedList<PathConstraintData>)RuntimeBinding.Get(data, "pathConstraints")!).Items[index];
				if (kind == SpineTimelineKind.PathConstraintPosition ? (int)(PositionMode)RuntimeBinding.Get(constraint, "positionMode")! == 0 : (int)(SpacingMode)RuntimeBinding.Get(constraint, "spacingMode")! <= 1) scale = 0.5f;
			}
			var times = input.Times; var values = input.Values; var curveTypes = input.CurveTypes.Span; var curveParams = input.CurveParams;
			int width = timeline switch { RotateTimeline or PathConstraintPositionTimeline => 1, TranslateTimeline or PathConstraintMixTimeline => 2, TransformConstraintTimeline => 4, _ => 0 };
			if (values.Count != count * width) throw new InvalidDataException($"Animation timeline {kind} carries {values.Count} values for {count} frames.");
			if (timeline is CurveTimeline && curveTypes.Length != Math.Max(count - 1, 0)) throw new InvalidDataException($"Animation timeline {kind} carries {curveTypes.Length} curves for {count} frames.");
			if (timeline is AttachmentTimeline && (input.Names.Count != count || input.NamesAbsent.Count != count)) throw new InvalidDataException("Attachment timeline names do not match its frames.");
			if (timeline is DeformTimeline && (input.Counts.Count != count || input.Integers.Count != count)) throw new InvalidDataException("Deform timeline offsets do not match its frames.");
			float[]? baseVertices = null; int[]? deformBones = null; int parameter = 0, vertex = 0;
			for (int i = 0; i < count; i++)
			{
				float time = times[i];
				if (timeline is AttachmentTimeline attachment) attachment.SetFrame(i, time, input.NamesAbsent[i] ? null! : input.Names[i]);
				else if (timeline is DeformTimeline deform)
				{
					if (baseVertices is null)
					{
						var path = (PathAttachment)data.Skins.Items[index].GetAttachment(input.DeformSlot, input.DeformAttachment);
						baseVertices = (float[])RuntimeBinding.Get(path, "vertices")!; deformBones = (int[]?)RuntimeBinding.Get(path, "bones");
					}
					int supplied = input.Counts[i];
					var vertices = supplied == 0 ? deformBones is null ? baseVertices : new float[baseVertices.Length / 3 * 2] : new float[deformBones is null ? baseVertices.Length : baseVertices.Length / 3 * 2];
					if (supplied != 0)
					{
						int start = input.Integers[i]; for (int k = 0; k < supplied; k++) vertices[start++] = input.Vertices[vertex + k] * 0.5f;
						if (deformBones is null) for (int j = 0; j < vertices.Length; j++) vertices[j] += baseVertices[j];
					}
					vertex += supplied;
					deform.SetFrame(i, time, vertices);
				}
				else
				{
					int o = i * width;
					switch (timeline)
					{
						case RotateTimeline rotate: rotate.SetFrame(i, time, values[o] * scale); break;
						case TranslateTimeline translate: translate.SetFrame(i, time, values[o] * scale, values[o + 1] * scale); break;
						case TransformConstraintTimeline transform: transform.SetFrame(i, time, values[o] * scale, values[o + 1] * scale, values[o + 2] * scale, values[o + 3] * scale); break;
						case PathConstraintPositionTimeline position: position.SetFrame(i, time, values[o] * scale); break;
						case PathConstraintMixTimeline mix: mix.SetFrame(i, time, values[o] * scale, values[o + 1] * scale); break;
						default: throw new InvalidDataException("Animation timeline " + kind + " has no frame reader.");
					}
				}
				if (timeline is CurveTimeline curve && i < count - 1)
				{
					int curveType = curveTypes[i];
					if (curveType == 1) curve.SetStepped(i);
					else if (curveType == 2) { curve.SetCurve(i, curveParams[parameter], curveParams[parameter + 1], curveParams[parameter + 2], curveParams[parameter + 3]); parameter += 4; }
					else if (curveType != 0) throw new InvalidDataException("Unknown animation curve " + curveType);
				}
			}
		}
		return timeline;
	}
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static void RequireUnsubscribedEvents(BattleAnimKitController controller)
	{
		var state = controller.state;
		if (stateEvent(state) is not null) throw new NotSupportedException("animation event subscriptions require full event data; this resource projection provides ordered event identity only.");
		bool zeroMix = zeroMixRenderEffects.TryGetValue(controller, out _);
		var tracks = stateTracks(state);
		var items = tracks.Items;
		for (int i = 0, count = tracks.Count; i < count; i++)
			for (var current = items[i]; current is not null; current = trackMixingFrom(current))
			{
				if (zeroMix && trackMixDuration(current) != 0)
					throw new NotSupportedException("Projected effect deform cannot acquire a nonzero runtime mix.");
				if (trackEvent(current) is not null) throw new NotSupportedException("Track event consumer is outside the unsubscribed animation projection.");
			}
	}
	private static Timeline Deform(int skin, int slot, string name, int count, SkeletonData data, bool[] retainedSlots)
	{
		if ((uint)slot >= (uint)retainedSlots.Length) throw new AnimationInputReadException("Invalid Deform slot.");
		var attachment = data.Skins.Items[skin].GetAttachment(slot, name);
		if (attachment is not VertexAttachment vertex) throw new AnimationInputReadException("Missing/wrong Deform attachment.");
		var timeline = new DeformTimeline(count, slot, vertex);
		// A path with no constraint target is a render-only attachment. Preserve its ID for mixing
		// without applying deformation to a slot whose attachment timeline was pruned.
		return retainedSlots[slot] && attachment is PathAttachment ? timeline : SharedPropertyOnly(timeline.PropertyId);
	}
	private sealed class AnimationInputReadException(string message) : Exception(message);
	// The original DAMAGE callback finds EventTimeline and reads its first authored time.
	// Event payload delivery remains outside the explicitly unsubscribed host mode.
	// Only timeline identity and timing are supplied here; event names and payloads must come from explicit inputs.
	private sealed class UnsubscribedEvents : EventTimeline, Timeline, global::OpenPCR.INoOpTimeline
	{
		public UnsubscribedEvents(IReadOnlyList<float> times) : base(times.Count)
		{
			setEventTimelineFrames(this, times.ToArray());
		}
		public new void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<global::OpenPCR.AnimKit.Event> firedEvents, float alpha, MixPose pose, MixDirection direction) { }
	}
	private sealed class RenderAttachment(string name) : Attachment(name);
	// AnimationState.ApplyMixingFrom skips attachment and draw order timelines by type before adding to totalAlpha, so
	// render-only ones keep their type and property identity and only their Apply is empty.
	private sealed class RenderAttachments : AttachmentTimeline, Timeline, global::OpenPCR.INoOpTimeline
	{
		public RenderAttachments(int frameCount, int slotIndex) : base(frameCount < 0 ? frameCount : 0, slotIndex) { }
		public new void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<global::OpenPCR.AnimKit.Event> firedEvents, float alpha, MixPose pose, MixDirection direction) { }
	}
	private sealed class RenderDrawOrder : DrawOrderTimeline, Timeline, global::OpenPCR.INoOpTimeline
	{
		public RenderDrawOrder(int frameCount) : base(frameCount < 0 ? frameCount : 0) { }
		public new void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<global::OpenPCR.AnimKit.Event> firedEvents, float alpha, MixPose pose, MixDirection direction) { }
	}
	private sealed class PropertyOnly(int propertyId) : Timeline, global::OpenPCR.INoOpTimeline
	{
		public int PropertyId => propertyId;
		public void Apply(Skeleton skeleton, float lastTime, float time, ExposedList<global::OpenPCR.AnimKit.Event> firedEvents, float alpha, MixPose pose, MixDirection direction) { }
	}
}
