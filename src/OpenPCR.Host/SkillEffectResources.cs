using global::Elements;
using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Elements.Battle;
using Pcr.Prefab;

namespace OpenPCR.Host;

/// <summary>Authored prefab identities and particle lifetimes; never inferred from an action.</summary>
internal sealed class SkillEffectResources
{
	public readonly record struct AuthoredPosition(float X, float Y, float Z);
	/// <summary>One effect prefab: its first component (Schema/effect_component.proto) and the prefab fields read with it.</summary>
	public sealed record Resource(long BundleId, long PathId, string Name, string ComponentClass, bool Repeat,
		float? ParticleDuration, AuthoredPosition Position, EffectComponent Data);
	private readonly ResourceDatabases databases;
	private readonly BattlePrefabs prefabs;
	private readonly Dictionary<(long BundleId, long PathId), Resource> resources = new();
	public SkillEffectResources(ResourceDatabases databases, BattlePrefabs prefabs) { this.databases = databases; this.prefabs = prefabs; }
	private const string Columns = "SELECT bundle_id,path_id,name,component_class,component_count,repeat,particle_state,particle_duration,root_x,root_y,root_z,data,bone_timeline FROM effect ";
	/// <summary>
	/// The prefab of that name in the lowest bundle. A second prefab of that name in the same bundle makes the name
	/// ambiguous; one in another bundle must be the same single-component record.
	/// </summary>
	public Resource Read(string name)
	{
		var command = PreparedStatements.Get(databases.Prefab, Columns + "WHERE name=$name ORDER BY bundle_id,path_id", ("$name", Microsoft.Data.Sqlite.SqliteType.Text));
		command.Parameters["$name"].Value = name;
		using var reader = command.ExecuteReader();
		Resource? result = null;
		while (reader.Read())
		{
			var (next, count) = Row(reader);
			if (result is null) result = next;
			else if (result.BundleId == next.BundleId || count != 1 || result with { BundleId = next.BundleId } != next) throw new InvalidDataException("Ambiguous authored effect identity: " + name);
		}
		return Cache(result ?? throw new InvalidDataException("Missing authored effect: " + name));
	}
	/// <summary>A deployment-wide path ID, as the extractor resolved it across bundles (<c>effect_resolution</c>).</summary>
	public Resource Read(long pathId)
	{
		var command = PreparedStatements.Get(databases.Prefab, "SELECT bundle_id,state FROM effect_resolution WHERE path_id=$id", ("$id", Microsoft.Data.Sqlite.SqliteType.Integer));
		command.Parameters["$id"].Value = pathId;
		long bundleId;
		using (var reader = command.ExecuteReader())
		{
			if (!reader.Read()) throw new InvalidDataException("Missing authored effect: " + pathId);
			if ((EffectResolution)reader.GetInt32(1) != EffectResolution.Resolved) throw new InvalidDataException("Ambiguous authored effect identity: " + pathId);
			bundleId = reader.GetInt64(0);
		}
		return ReadIn(bundleId, pathId);
	}
	/// <summary>An effect pointer of a unit prefab tree, as its closure resolved it; the same outcomes as <see cref="Read(long)"/>.</summary>
	public Resource Read(ClosureEffect effect) => effect.Resolution switch
	{
		EffectResolution.Resolved => ReadIn(effect.BundleId, effect.PathId),
		EffectResolution.Ambiguous => throw new InvalidDataException("Ambiguous authored effect identity: " + effect.PathId),
		EffectResolution.Missing => throw new InvalidDataException("Missing authored effect: " + effect.PathId),
		_ => throw new InvalidDataException("Unknown effect resolution: " + effect.Resolution)
	};
	public Resource ReadChild(Resource parent, long id) => ReadIn(parent.BundleId, id);
	private Resource ReadIn(long bundleId, long pathId)
	{
		if (resources.TryGetValue((bundleId, pathId), out var cached)) return cached;
		var command = PreparedStatements.Get(databases.Prefab, Columns + "WHERE bundle_id=$bundle AND path_id=$id", ("$bundle", Microsoft.Data.Sqlite.SqliteType.Integer), ("$id", Microsoft.Data.Sqlite.SqliteType.Integer));
		command.Parameters["$bundle"].Value = bundleId; command.Parameters["$id"].Value = pathId;
		using var reader = command.ExecuteReader();
		if (!reader.Read()) throw new InvalidDataException("Missing authored effect: " + pathId);
		return Cache(Row(reader).Resource);
	}
	private static readonly DeploymentCache<long, Resource> common = new();
	private static readonly Action<SkillEffectCtrl, bool> setIsRepeat = CompileFieldSetter<SkillEffectCtrl, bool>("isRepeat");
	private static readonly Action<SkillEffectCtrl, bool> setIsCommon = CompileFieldSetter<SkillEffectCtrl, bool>("isCommon");
	private static readonly Action<SkillEffectCtrl, eBattleSkillSeType> setSeType = CompileFieldSetter<SkillEffectCtrl, eBattleSkillSeType>("seType");
	private static readonly Action<SkillEffectCtrl, Dictionary<Renderer, SkillEffectCtrl.SortOrderAndOffset>> setParticleRendererDictionary =
		CompileFieldSetter<SkillEffectCtrl, Dictionary<Renderer, SkillEffectCtrl.SortOrderAndOffset>>("particleRendererDictionary");
	private static readonly Action<FirearmCtrl, float> setFirearmHitDelay = CompileFieldSetter<FirearmCtrl, float>("HitDelay");
	private static readonly Action<FirearmCtrl, float> setFirearmMoveRate = CompileFieldSetter<FirearmCtrl, float>("MoveRate");
	private static readonly Action<FirearmCtrl, float> setFirearmDuration = CompileFieldSetter<FirearmCtrl, float>("duration");
	private static readonly Action<FirearmCtrl, float> setFirearmStartRotate = CompileFieldSetter<FirearmCtrl, float>("startRotate");
	private static readonly Action<FirearmCtrl, float> setFirearmEndRotate = CompileFieldSetter<FirearmCtrl, float>("endRotate");
	private static readonly Action<AnimKitNormalEffect, bool> setNormalRoop = CompileFieldSetter<AnimKitNormalEffect, bool>("Roop");
	private static readonly Action<AnimKitNormalEffect, bool> setNormalConsiderCutInSkip = CompileFieldSetter<AnimKitNormalEffect, bool>("ConsiderCutInSkip");
	private static readonly Action<AnimKitNormalEffect, bool> setNormalUseFrontToBack = CompileFieldSetter<AnimKitNormalEffect, bool>("useFrontToBack");
	private static readonly Action<AnimKitNormalEffect, bool> setNormalIsFrontSort = CompileFieldSetter<AnimKitNormalEffect, bool>("isFrontSort");
	private static readonly Action<AnimKitNormalEffect, float> setNormalFrontToBackTime = CompileFieldSetter<AnimKitNormalEffect, float>("frontToBackTime");
	private static readonly Action<AnimKitNormalEffect, List<PrefabWithTime>> setNormalBoneFollowEffectPrefab = CompileFieldSetter<AnimKitNormalEffect, List<PrefabWithTime>>("BoneFollowEffectPrefab");
	private static readonly ConcurrentDictionary<(Type, string), Action<object, int>> intFieldSetters = new();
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
	private static Action<object, int> CompileIntFieldSetter((Type Declaring, string Name) key)
	{
		var field = key.Declaring.GetField(key.Name, RuntimeBinding.Members) ?? throw new MissingFieldException(key.Declaring.FullName, key.Name);
		var target = Expression.Parameter(typeof(object));
		var value = Expression.Parameter(typeof(int));
		Expression rhs = field.FieldType == typeof(int) ? value : Expression.Convert(value, field.FieldType);
		var lhs = Expression.Field(Expression.Convert(target, field.DeclaringType!), field);
		return Expression.Lambda<Action<object, int>>(Expression.Assign(lhs, rhs), target, value).Compile();
	}
	/// <summary>Common effects are read once per deployed prefab file; the battle still keeps one instance per identity.</summary>
	public Resource ReadCommon(long pathId)
	{
		var resource = common.GetOrAdd(databases.PrefabIdentity, pathId, id => Read(id));
		return Cache(resource);
	}
	private Resource Cache(Resource resource)
	{
		var identity = (resource.BundleId, resource.PathId);
		if (!resources.TryGetValue(identity, out var cached)) resources.Add(identity, cached = resource);
		return cached;
	}
	private static (Resource Resource, long ComponentCount) Row(Microsoft.Data.Sqlite.SqliteDataReader reader)
	{
		string name = reader.GetString(2);
		if (reader.GetInt32(12) != 0) throw new NotSupportedException("EffectBoneTimeLineData requires its bone timeline producer and logic bone names: " + name);
		float? duration = reader.GetInt32(6) switch
		{
			0 => null,
			1 => Scalar(reader[7]),
			2 => throw new InvalidDataException("Missing particle duration: " + name),
			3 => throw new InvalidDataException("Ambiguous particle duration: " + name),
			var state => throw new InvalidDataException("Unknown particle state: " + state)
		};
		var data = EffectComponent.Parser.ParseFrom((byte[])reader[11]);
		if (data.FormatVersion != 2) throw new InvalidDataException($"Effect component {name} requires format 2, found {data.FormatVersion}. Run PrefabExtractor sync to refresh skill_effect bundles.");
		return (new Resource(reader.GetInt64(0), reader.GetInt64(1), name, reader.GetString(3), reader.GetInt32(5) != 0, duration,
			new AuthoredPosition(Scalar(reader[8]), Scalar(reader[9]), Scalar(reader[10])), data), reader.GetInt64(4));
	}
	private static float Scalar(object input) => input is byte[] bytes && bytes.Length == 8 ? (float)BitConverter.ToDouble(bytes) : throw new InvalidDataException("Authored float must retain its float64 bytes.");
	public float CircleChildX(Resource resource, int index)
	{
		using var command = databases.Prefab.CreateCommand();
		command.CommandText = "SELECT local_position_x FROM circle_effect_child WHERE bundle_id=$bundle AND prefab_name=$name AND child_index=$index";
		command.Parameters.AddWithValue("$bundle", resource.BundleId); command.Parameters.AddWithValue("$name", resource.Name); command.Parameters.AddWithValue("$index", index);
		return command.ExecuteScalar() is byte[] bytes && bytes.Length == 4 ? BitConverter.ToSingle(bytes) : throw new InvalidDataException("Missing authored circle child position.");
	}
	public bool Enabled(Resource resource) => resource.Data.Enabled switch
	{
		0 => false,
		1 => true,
		_ => throw new InvalidDataException("Invalid authored component enabled flag: " + resource.Name)
	};
	private TweenPosition[] ReadTweeners(Resource resource, IReadOnlyList<Pptr> pointers)
	{
		if (pointers.Count == 0) return Array.Empty<TweenPosition>();
		var result = new TweenPosition[pointers.Count];
		var instances = new Dictionary<long, TweenPosition>();
		int index = 0;
		foreach (var pointer in pointers)
		{
			long id = pointer.PathId;
			if (id == 0) { index++; continue; } // Preserve the authored null slot. Pause skips it and restart still fails.
			if (pointer.FileId != 0) throw new NotSupportedException("Effect tweener requires its external serialized file.");
			if (!instances.TryGetValue(id, out var tween))
			{
				using var command = databases.Prefab.CreateCommand();
				command.CommandText = "SELECT component_class,data FROM effect_tweener WHERE bundle_id=$bundle AND component_path_id=$id";
				command.Parameters.AddWithValue("$bundle", resource.BundleId); command.Parameters.AddWithValue("$id", id);
				using var reader = command.ExecuteReader();
				if (!reader.Read()) throw new InvalidDataException("Missing authored effect tweener: " + id);
				if (reader.GetString(0) != nameof(TweenPosition)) throw new NotSupportedException("Effect renderer projection requires TweenPosition.");
				var data = EffectTweener.Parser.ParseFrom((byte[])reader[1]);
				if (data.FormatVersion != 1) throw new InvalidDataException("Unsupported effect tweener format version: " + data.FormatVersion);
				if (data.OnFinishedCount != 0 || (data.EventReceiver?.PathId ?? 0) != 0 || !string.IsNullOrEmpty(data.CallWhenFinished))
					throw new NotSupportedException("Authored effect tweener has completion callbacks.");
				// The callback-free renderer object has no engine registration, interpolator or clock.
				tween = (TweenPosition)RuntimeHelpers.GetUninitializedObject(typeof(TweenPosition));
				tween.onFinished = new List<EventDelegate>(); tween.callWhenFinished = data.HasCallWhenFinished ? data.CallWhenFinished : null!;
				PreparedEffectInputs.BindRendererOnlyTweener(tween, () => (tween.onFinished is null || tween.onFinished.Count == 0) && ReferenceEquals(tween.eventReceiver, null) && string.IsNullOrEmpty(tween.callWhenFinished));
				instances.Add(id, tween);
			}
			result[index++] = tween;
		}
		return result;
	}
	private SkillEffectCtrl InstantiateEffect(Resource resource)
	{
		switch (resource.ComponentClass)
		{
			case "SkillEffectCtrl": Enabled(resource); return new SkillEffectCtrl();
			case "FirearmCtrl": Enabled(resource); return new FirearmCtrl();
			case "FirearmCtrlEx": Enabled(resource); return new FirearmCtrlEx();
			case "SpineNormalEffect": Enabled(resource); return new AnimKitNormalEffect();
			case "SpineNormalEffectStar3Shadow": Enabled(resource); return new AnimKitNormalEffectStar3Shadow();
			case "FieldEffectController": Enabled(resource); return new FieldEffectController();
			case "CircleEffectController": Enabled(resource); return new CircleEffectController();
			case "HitEffectController": Enabled(resource); return new HitEffectController();
			case "ChangeColorEffect": Enabled(resource); return new ChangeColorEffect();
			case "ChangeColorEffectEx": Enabled(resource); return new ChangeColorEffectEx();
			case "ChangeSpineSpeedEffect": Enabled(resource); return new ChangeAnimKitSpeedEffect();
			case "ShadowSkinChangeEffectCtrl": Enabled(resource); return new ShadowSkinChangeEffectCtrl();
			case "ShadowChangeEffectCtrl": Enabled(resource); return new ShadowChangeEffectCtrl();
			case "AwakeUbNoneStopEffect": Enabled(resource); return new AwakeUbNoneStopEffect();
			case "BlurEffect": Enabled(resource); return (SkillEffectCtrl)Activator.CreateInstance(typeof(BlurEffect))!;
			case "CountDownEffectCtrl": Enabled(resource); return new CountDownEffectCtrl();
			case "MimiSwordEffectCtrl": Enabled(resource); return new MimiSwordEffectCtrl();
			case "TargetNumEnableDisableEffect": Enabled(resource); return new TargetNumEnableDisableEffect();
			case "SpineFireArm": Enabled(resource); return new AnimKitFireArm();
			case "SpineCowFireArm": Enabled(resource); return new AnimKitCowFireArm();
			case "TweenInitEffectCtrl": Enabled(resource); return new TweenInitEffectCtrl();
			case "ChangeRotateEffect": Enabled(resource); return new ChangeRotateEffect();
		}
		// Resource component IDs retain their original spelling; only exact approved CLR type identities change.
		var type = resource.ComponentClass switch
		{
			"SpineController" => typeof(global::Elements.AnimKitController),
			"SpineManager" => typeof(global::Elements.AnimKitManager),
			"SpineResourceInfo" => typeof(global::Elements.AnimKitResourceInfo),
			"eSpineBinaryAnimationId" => typeof(global::Elements.eAnimKitBinaryAnimationId),
			"eSpineCharacterAnimeId" => typeof(global::Elements.eAnimKitCharacterAnimeId),
			"eSpineType" => typeof(global::Elements.eAnimKitType),
			"BattleSpineController" => typeof(global::Elements.BattleAnimKitController),
			"ExceptNGUIRoot" => typeof(global::Elements.ExceptUIRoot),
			"SpineDefine" => typeof(global::Elements.AnimKitDefine),
			"SpineConverterDefine" => typeof(global::Elements.AnimKitConverterDefine),
			"eSpineConvertCategoryType" => typeof(global::Elements.eAnimKitConvertCategoryType),
			"ResourceDefineSpine" => typeof(global::Elements.ResourceDefineAnimKit),
			"SpineTypeExtensions" => typeof(global::Elements.AnimKitTypeExtensions),
			"SpineGroundScale" => typeof(global::Elements.AnimKitGroundScale),
			"BattleUnitBaseSpineController" => typeof(global::Elements.BattleUnitBaseAnimKitController),
			"AnimKitController" or "AnimKitManager" or "AnimKitResourceInfo" or "eAnimKitBinaryAnimationId" or "eAnimKitCharacterAnimeId" or "eAnimKitType" or "ChangeAnimKitSpeedEffect" or "BattleAnimKitController" or "AnimKitCowFireArm" or "AnimKitFireArm" or "AnimKitNormalEffect" or "ExceptUiRoot" or "ExceptUIRoot" or "AnimKitDefine" or "AnimKitConverterDefine" or "eAnimKitConvertCategoryType" or "ResourceDefineAnimKit" or "AnimKitTypeExtensions" or "AnimKitNormalEffectStar3Shadow" or "AnimKitGroundScale" or "BattleUnitBaseAnimKitController" => throw new InvalidDataException("Unknown effect controller: " + resource.ComponentClass),
			_ => typeof(SkillEffectCtrl).Assembly.GetType("Elements." + resource.ComponentClass) ?? throw new InvalidDataException("Unknown effect controller: " + resource.ComponentClass)
		};
		if (!typeof(SkillEffectCtrl).IsAssignableFrom(type)) throw new InvalidDataException("Authored component is not a SkillEffectCtrl.");
		if (typeof(AnimKitNormalEffect).IsAssignableFrom(type) && type != typeof(AnimKitNormalEffect) && type != typeof(AnimKitNormalEffectStar3Shadow))
			throw new NotSupportedException("Derived effect requires its numerical geometry producer: " + resource.Name);
		throw new NotSupportedException("Effect requires its authored field/lifecycle producer: " + resource.ComponentClass);
	}
	public SkillEffectCtrl Create(Resource resource, Func<Resource, long, GameObject>? childPrefab = null)
	{
		var input = resource.Data;
		// Only the existing callback-free effect TweenPosition inputs have a renderer projection.
		if (input.TweenRotCount != 0) throw new NotSupportedException(resource.Name + " requires authored TweenRotList");
		var effect = InstantiateEffect(resource);
		var type = effect.GetType();
		effect.TweenerList = ReadTweeners(resource, input.Tweeners);
		setIsRepeat(effect, resource.Repeat);
		setIsCommon(effect, input.IsCommon != 0);
		setSeType(effect, (eBattleSkillSeType)input.SeType);
		T Block<T>(T? block) where T : class => block ?? throw new InvalidDataException(resource.Name + " lacks the authored fields of " + typeof(T).Name);
		if (effect is MimiSwordEffectCtrl)
			RuntimeBinding.Set(effect, "stopAnimationName", Block(input.MimiSword).StopAnimationName);
		if (effect is AwakeUbNoneStopEffect)
		{
			var data = Block(input.AwakeUbNoneStop);
			RuntimeBinding.Set(effect, "displayType", (AwakeUbNoneStopEffect.eDisplayType)data.DisplayType);
			RuntimeBinding.Set(effect, "startHpPercentage", data.StartHpPercentage);
		}
		if (effect is BlurEffect)
		{
			var data = Block(input.Blur);
			RuntimeBinding.Set(effect, "blueEffectData", new BlurEffect.BlurEffectData
			{
				StartTime = data.StartTime,
				Value = data.Value,
				StartDuration = data.StartDuration,
				Duration = data.Duration,
				EndDuration = data.EndDuration
			});
		}
		if (effect is CountDownEffectCtrl countdown)
		{
			countdown.CountEndEffectData = new List<CountEndEffectData>();
			foreach (var record in Block(input.CountDown).CountEndEffectData)
			{
				GameObject Resolve(Pptr? pointer)
				{
					long id = Block(pointer).PathId;
					if (id == 0) return null!;
					if (childPrefab is null) throw new InvalidOperationException("Countdown end effect requires a prepared resource producer.");
					// Python's verified end-effect adapter uses the unique deployed PathID
					// for external pointers; Read rejects conflicting bundle identities.
					var child = pointer!.FileId == 0 ? ReadChild(resource, id) : Read(id);
					return childPrefab(child, id);
				}
				countdown.CountEndEffectData.Add(new CountEndEffectData { Prefab = Resolve(record.Prefab), PrefabLeft = Resolve(record.PrefabLeft), Time = record.Time });
			}
		}
		if (effect is ChangeAnimKitSpeedEffect)
		{
			var data = Block(input.ChangeSpeed);
			RuntimeBinding.Set(effect, "startTimeScale", data.StartTimeScale); RuntimeBinding.Set(effect, "startDuration", data.StartDuration);
			RuntimeBinding.Set(effect, "duration", data.Duration); RuntimeBinding.Set(effect, "endDuration", data.EndDuration); RuntimeBinding.Set(effect, "timeScale", data.TimeScale);
			RuntimeBinding.Set(effect, "startEasingType", (CustomEasing.eType)data.StartEasingType); RuntimeBinding.Set(effect, "endEasingType", (CustomEasing.eType)data.EndEasingType);
		}
		if (effect is ChangeRotateEffect)
		{
			var data = Block(input.ChangeRotate);
			RuntimeBinding.Set(effect, "startAngle", data.StartAngle); RuntimeBinding.Set(effect, "startDuration", data.StartDuration);
			RuntimeBinding.Set(effect, "duration", data.Duration); RuntimeBinding.Set(effect, "endDuration", data.EndDuration); RuntimeBinding.Set(effect, "angle", data.Angle);
			RuntimeBinding.Set(effect, "startEasingType", (CustomEasing.eType)data.StartEasingType); RuntimeBinding.Set(effect, "endEasingType", (CustomEasing.eType)data.EndEasingType);
			var center = Block(data.CenterPos); RuntimeBinding.Set(effect, "centerPos", new Vector2(center.X, center.Y));
			RuntimeBinding.Set(effect, "reverseMode", data.ReverseMode != 0);
		}
		if (effect is ShadowSkinChangeEffectCtrl)
		{
			var settingType = type.GetNestedType("ShadowSkinTextureChange", RuntimeBinding.Members) ?? throw new InvalidDataException("Missing shadow skin setting declaration.");
			var settings = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(settingType))!;
			foreach (int skinId in Block(input.ShadowSkinChange).SkinId)
			{
				var setting = RuntimeHelpers.GetUninitializedObject(settingType);
				RuntimeBinding.Set(setting, "SkinId", skinId);
				// Child texture objects have no simulation consumer; retain authored setting count.
				settings.Add(setting);
			}
			RuntimeBinding.Set(effect, "shadowSkinTextureSetting", settings);
		}
		if (effect is ChangeColorEffect)
		{
			// Native/Python retain all three phase durations, alpha/aura gates and sort state.
			var data = Block(input.ChangeColor);
			RuntimeBinding.Set(effect, "startDuration", data.StartDuration); RuntimeBinding.Set(effect, "duration", data.Duration); RuntimeBinding.Set(effect, "endDuration", data.EndDuration);
			RuntimeBinding.Set(effect, "setSortBack", data.SetSortBack != 0); RuntimeBinding.Set(effect, "exceptOwner", data.ExceptOwner != 0);
			static Color Color(EffectColor? c) => c is null ? throw new InvalidDataException("Missing authored color.") : new Color(c.R, c.G, c.B, c.A);
			RuntimeBinding.Set(effect, "additiveColor", Color(data.AdditiveColor)); RuntimeBinding.Set(effect, "multiplyColor", Color(data.MultiplyColor));
		}
		static Vector3 Vector(EffectVector3? value) => value is null ? throw new InvalidDataException("Missing authored vector.") : new(value.X, value.Y, value.Z);
		if (effect is FirearmCtrl firearm)
		{
			var data = Block(input.Firearm);
			setFirearmHitDelay(firearm, data.HitDelay); setFirearmMoveRate(firearm, data.MoveRate); setFirearmDuration(firearm, data.Duration);
			setFirearmStartRotate(firearm, data.StartRotate); setFirearmEndRotate(firearm, data.EndRotate);
			firearm.MoveType = (eMoveTypes)data.MoveType;
			var bounds = new Bounds(); bounds.center = Vector(data.ColliderCenter); bounds.extents = Vector(data.ColliderExtent);
			firearm.ColliderBox = bounds;
		}
		GameObject ResolveProjectileChild(Pptr? pointer)
		{
			long id = Block(pointer).PathId;
			if (id == 0) return null!;
			if (pointer!.FileId != 0 || childPrefab is null)
				throw new NotSupportedException("Projectile requires a same-bundle authored child effect producer.");
			var child = ReadChild(resource, id); return childPrefab(child, id);
		}
		void SetInt(Type declaring, string name, int value)
			=> intFieldSetters.GetOrAdd((declaring, name), CompileIntFieldSetter)(effect, value);
		if (effect is AnimKitFireArm)
		{
			var data = Block(input.SpineFireArm);
			RuntimeBinding.Set(effect, "WalkEffectPrefab", data.WalkEffectPrefab.Select(ResolveProjectileChild).ToList());
			RuntimeBinding.Set(effect, "WalkEffectPrefabLeft", data.WalkEffectPrefabLeft.Select(ResolveProjectileChild).ToList());
			SetInt(typeof(AnimKitFireArm), "skillId", data.SkillId); SetInt(typeof(AnimKitFireArm), "index", data.Index);
			SetInt(typeof(AnimKitFireArm), "sortOrder", data.SortOrder); SetInt(typeof(AnimKitFireArm), "sortOrderType", data.SortOrderType);
			RuntimeBinding.Set(effect, "moveDuration", data.MoveDuration); RuntimeBinding.Set(effect, "sortChangeTime", data.SortChangeTime);
			RuntimeBinding.Set(effect, "isLeftDir", data.IsLeftDir != 0);
			RuntimeBinding.Set(effect, "targetPosition", Vector(data.TargetPosition));
		}
		if (effect is AnimKitCowFireArm)
		{
			var data = Block(input.SpineCowFireArm);
			RuntimeBinding.Set(effect, "WalkEffectPrefab", ResolveProjectileChild(data.WalkEffectPrefab));
			RuntimeBinding.Set(effect, "ReturnWalkEffectPrefab", ResolveProjectileChild(data.ReturnWalkEffectPrefab));
			RuntimeBinding.Set(effect, "AttackEffectPrefab", ResolveProjectileChild(data.AttackEffectPrefab));
			RuntimeBinding.Set(effect, "skillId", data.SkillId); RuntimeBinding.Set(effect, "index", data.Index);
			RuntimeBinding.Set(effect, "isLeftDir", data.IsLeftDir != 0);
			// A serialized input object, like UnitPrefabBindings.Shake; real reset/easing/RNG are mirror consumers.
			var shake = (global::Elements.ShakeEffect)RuntimeHelpers.GetUninitializedObject(typeof(global::Elements.ShakeEffect));
			var source = Block(data.Shake);
			shake.ShakeType = (Elements.Battle.Core.ShakeType)source.ShakeType;
			shake.TargetMotion = source.TargetMotion;
			RuntimeBinding.Set(shake, "StartTime", source.StartTime); RuntimeBinding.Set(shake, "Duration", source.Duration);
			RuntimeBinding.Set(shake, "StartAmplitude", source.StartAmplitude); RuntimeBinding.Set(shake, "EndAmplitude", source.EndAmplitude);
			RuntimeBinding.Set(shake, "StartFrequency", source.StartFrequency); RuntimeBinding.Set(shake, "EndFrequency", source.EndFrequency);
			RuntimeBinding.Set(shake, "Rotation", source.Rotation);
			RuntimeBinding.Set(effect, "shake", shake);
		}
		if (effect is CircleEffectController circle)
		{
			var data = Block(input.Circle);
			RuntimeBinding.Set(effect, "duration", data.Duration); RuntimeBinding.Set(effect, "Radius", data.Radius); RuntimeBinding.Set(effect, "Roll", data.Roll);
			RuntimeBinding.Set(effect, "Yaw", data.Yaw); RuntimeBinding.Set(effect, "angularVelocity", data.AngularVelocity);
			circle.FollowXY = data.FollowXy != 0;
			using var command = databases.Prefab.CreateCommand();
			command.CommandText = "SELECT child_index,local_position_x,start_pitch FROM circle_effect_child WHERE bundle_id=$bundle AND prefab_name=$name ORDER BY child_index";
			command.Parameters.AddWithValue("$bundle", resource.BundleId); command.Parameters.AddWithValue("$name", resource.Name);
			using var reader = command.ExecuteReader();
			circle.Children = new List<CircleEffectChild>();
			while (reader.Read())
			{
				if (reader.GetInt32(0) != circle.Children.Count) throw new InvalidDataException("Non-contiguous authored circle children.");
				circle.Children.Add(new CircleEffectChild { StartPitch = BitConverter.ToSingle((byte[])reader[2]) });
			}
			if (circle.Children.Count != data.ChildrenCount) throw new InvalidDataException("Circle child component identity/count mismatch.");
		}
		if (effect is FieldEffectController)
		{
			var data = Block(input.Field);
			if (data.EndEffectPrefabCount != 0)
				throw new NotSupportedException(resource.Name + " requires authored end-effect callbacks.");
			RuntimeBinding.Set(effect, "EndEffectPrefab", new List<PrefabWithTime>());
			RuntimeBinding.Set(effect, "IsBehindSortBackBoss", data.IsBehindSortBackBoss != 0);
			RuntimeBinding.Set(effect, "DisplayCenter", data.DisplayCenter != 0);
			RuntimeBinding.Set(effect, "EndDuration", data.EndDuration);
		}
		if (effect is AnimKitNormalEffect normal)
		{
			var data = Block(input.Normal);
			if (Block(data.TweenPosition).PathId != 0)
				throw new NotSupportedException(resource.Name + " requires tween callbacks.");
			SetInt(typeof(AnimKitNormalEffect), "skillId", data.SkillId); SetInt(typeof(AnimKitNormalEffect), "index", data.Index);
			SetInt(typeof(AnimKitNormalEffect), "sortOrder", data.SortOrder); SetInt(typeof(AnimKitNormalEffect), "sortOrderType", data.SortOrderType);
			setNormalRoop(normal, data.Roop != 0); setNormalConsiderCutInSkip(normal, data.ConsiderCutInSkip != 0);
			setNormalUseFrontToBack(normal, data.UseFrontToBack != 0); setNormalIsFrontSort(normal, data.IsFrontSort != 0);
			setNormalFrontToBackTime(normal, data.FrontToBackTime);
			var children = new List<PrefabWithTime>();
			foreach (var record in data.BoneFollowEffectPrefab)
			{
				GameObject Resolve(Pptr? pointer)
				{
					long id = Block(pointer).PathId;
					if (id == 0) return null!;
					if (pointer!.FileId != 0 || childPrefab is null) throw new NotSupportedException("External/missing child effect resource producer.");
					var child = ReadChild(resource, id);
					if (child.ComponentClass != nameof(SkillEffectCtrl)) throw new NotSupportedException("Effect child requires numerical geometry/lifecycle producer: " + child.Name);
					return childPrefab(resource, id);
				}
				children.Add(new PrefabWithTime
				{
					Prefab = Resolve(record.Prefab),
					PrefabLeft = Resolve(record.PrefabLeft),
					Time = record.Time,
					SummonSkillIndex = record.SummonSkillIndex,
					TargetBoneName = prefabs.RequireLogicBone(record.TargetBoneName),
					IsTrackRotation = record.IsTrackRotation != 0,
					EffectDifficlty = (PrefabWithTime.eEffectDifficulty)record.EffectDifficlty
				});
			}
			setNormalBoneFollowEffectPrefab(normal, children);
			if (effect is AnimKitNormalEffectStar3Shadow)
			{
				var star = Block(input.Star3Shadow);
				RuntimeBinding.Set(effect, "Star1NormalIndex", star.Star1NormalIndex); RuntimeBinding.Set(effect, "Star3NormalIndex", star.Star3NormalIndex); RuntimeBinding.Set(effect, "Star6NormalIndex", star.Star6NormalIndex);
				RuntimeBinding.Set(effect, "Star1ShadowIndex", star.Star1ShadowIndex); RuntimeBinding.Set(effect, "Star3ShadowIndex", star.Star3ShadowIndex); RuntimeBinding.Set(effect, "Star6ShadowIndex", star.Star6ShadowIndex);
				RuntimeBinding.Set(effect, "Star1SkinId", star.Star1SkinId); RuntimeBinding.Set(effect, "Star3SkinId", star.Star3SkinId); RuntimeBinding.Set(effect, "Star6SkinId", star.Star6SkinId);
			}
		}
		// This collection is used exclusively for renderer-order outputs; no dummy renderers are created.
		setParticleRendererDictionary(effect, new Dictionary<Renderer, SkillEffectCtrl.SortOrderAndOffset>());
		PreparedEffectInputs.Bind(effect, resource.ParticleDuration); return effect;
	}
}
