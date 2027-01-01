using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Battle.Core;
using Pcr.Prefab;
using Skill = Elements.Skill;
using SkillEffect = Pcr.Prefab.SkillEffect;
using ShakeEffect = Elements.ShakeEffect;
using ScaleChanger = Elements.ScaleChanger;

namespace OpenPCR.Host;

/// <summary>Hydrates existing serialized fields. Gameplay expansion remains in UnitActionController.Initialize.</summary>
internal sealed class UnitPrefabBindings
{
	private readonly Func<int, Pptr, GameObject> prefab;
	private readonly BattlePrefabs inputs;
	public UnitPrefabBindings(Func<int, Pptr, GameObject> prefab, BattlePrefabs inputs)
	{
		this.prefab = prefab ?? throw new ArgumentNullException(nameof(prefab)); this.inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
	}
	private GameObject? Reference(int id, Pptr? pointer) => pointer is null || pointer.PathId == 0 ? null : prefab(id, pointer) ?? throw new InvalidDataException("Missing authored effect resource.");
	public void Bind(UnitPrefab tree, UnitCtrl unit, UnitActionController controller)
	{
		var geometry = tree.Geometry ?? throw new InvalidDataException("Missing unit geometry.");
		unit.UnitAppearDelay = geometry.UnitAppearDelay;
		unit.BossAppearDelay = geometry.BossAppearDelay;
		unit.BossDeltaX = geometry.BossDeltaX;
		unit.BossDeltaY = geometry.BossDeltaY;
		unit.BossBodyWidthOffset = geometry.BossBodyWidthOffset;
		unit.Scale = geometry.Scale;
		unit.BattleCameraSize = geometry.BattleCameraSize;
		unit.AllUnitCenter = geometry.AllUnitCenter;
		unit.UseTargetCursorOver = geometry.UseTargetCursorOver;
		unit.OverCursorSize = geometry.OverCursorSize;
		unit.DisableFlash = geometry.DisableFlash;
		unit.IsForceLeftDir = geometry.IsForceLeftDir;
		unit.BossSortIsBack = geometry.BossSortIsBack;
		unit.IsGameStartDepthBack = geometry.IsGameStartDepthBack;
		unit.OneRemainingDisableEffect = geometry.OneRemainingDisableEffect;
		foreach (string name in new[] { "gameStartEffects", "dieEffects", "damageEffects", "SummonEffects", "idleEffects", "auraEffects" }) RuntimeBinding.Set(unit, name, new List<PrefabWithTime>());
		foreach (string name in new[] { "gameStartShakes", "dieShakes", "damageShakes" }) RuntimeBinding.Set(unit, name, new List<ShakeEffect>());
		foreach (var group in tree.PresetEffects)
		{
			string name = group.Slot switch { PresetEffectSlot.GameStart => "gameStartEffects", PresetEffectSlot.Die => "dieEffects", PresetEffectSlot.Damage => "damageEffects", PresetEffectSlot.Summon => "SummonEffects", PresetEffectSlot.Idle => "idleEffects", PresetEffectSlot.Aura => "auraEffects", _ => throw new InvalidDataException("Unknown preset effect slot.") };
			var values = new List<PrefabWithTime>(group.Effects.Count);
			foreach (var effect in group.Effects)
				values.Add(new PrefabWithTime { Prefab = Reference(tree.PrefabId, effect.Prefab), PrefabLeft = Reference(tree.PrefabId, effect.PrefabLeft), Time = effect.Time, SummonSkillIndex = effect.SummonSkillIndex, TargetBoneName = inputs.RequireLogicBone(effect.TargetBoneName), EffectDifficlty = (PrefabWithTime.eEffectDifficulty)effect.EffectDifficulty, IsTrackRotation = effect.IsTrackRotation });
			RuntimeBinding.Set(unit, name, values);
		}
		foreach (var group in tree.UnitShakes)
		{
			string name = group.Slot switch { UnitShakeSlot.GameStartShakes => "gameStartShakes", UnitShakeSlot.DieShakes => "dieShakes", UnitShakeSlot.DamageShakes => "damageShakes", _ => throw new InvalidDataException("Unknown unit shake slot.") };
			var shakes = new List<ShakeEffect>(group.Shakes.Count);
			foreach (var shake in group.Shakes) shakes.Add(Shake(shake));
			RuntimeBinding.Set(unit, name, shakes);
		}
		// Prepared serialized values only. UnitCtrl.Initialize creates the actual
		// PartsData runtime copies through its existing constructor and master rows.
		var bossParts = new List<PartsData>(tree.BossParts.Count);
		foreach (var source in tree.BossParts)
		{
			if (source.PartIndex <= 0) throw new InvalidDataException("Serialized boss part requires its original positive index.");
			var part = (PartsData)RuntimeHelpers.GetUninitializedObject(typeof(PartsData));
			part.PositionX = source.PositionX;
			part.PositionY = source.PositionY;
			part.BodyWidthValue = source.BodyWidthValue;
			part.EnemyId = source.EnemyId;
			part.DisableStartBreakEffect = source.DisableStartBreakEffect;
			part.BreakEffectTime = source.BreakEffectTime;
			part.BreakEffectOffsetY = source.BreakEffectOffsetY;
			part.BreakEffectSize = source.BreakEffectSize;
			part.ChangeAttachmentStartTime = source.ChangeAttachmentStartTime;
			part.ChangeAttachmentEndTime = source.ChangeAttachmentEndTime;
			part.Index = source.PartIndex;
			var attachments = new List<BasePartsData.AttachmentNamePair>(source.Attachments.Count);
			foreach (var pair in source.Attachments)
				attachments.Add(new BasePartsData.AttachmentNamePair
				{
					TargetSlotName = pair.TargetSlotName,
					TargetAttachmentName = pair.TargetAttachmentName,
					AppliedSlotName = pair.AppliedSlotName,
					AppliedAttachmentName = pair.AppliedAttachmentName
				});
			part.AttachmentNamePairList = attachments;
			bossParts.Add(part);
		}
		unit.BossPartsList = bossParts;
		foreach (string name in new[] { "UnionBurstList", "MainSkillList", "SpecialSkillList", "SpecialSkillEvolutionList", "UnionBurstEvolutionList", "MainSkillEvolutionList", "MainSkillRevolutionList", "SpecialSkillRevolutionList", "SubUnionBurstList" }) RuntimeBinding.Set(controller, name, new List<Skill>());
		foreach (var source in tree.Slots.Where(slot => slot.SlotName != SlotName.AttackDetail).OrderBy(slot => slot.Ordinal))
		{
			var skill = ReadSkill(tree.PrefabId, source);
			string name = source.SlotName.ToString();
			if (source.SlotName is SlotName.Attack or SlotName.Annihilation) RuntimeBinding.Set(controller, name, skill);
			else
			{
				var list = RuntimeBinding.Get(controller, name) as List<Skill> ?? throw new InvalidDataException("Unknown skill slot " + name);
				if (list.Count != source.Ordinal) throw new InvalidDataException("Skill ordinals must be contiguous: " + name);
				list.Add(skill);
			}
		}
		var detail = tree.Slots.Single(slot => slot.SlotName == SlotName.AttackDetail && slot.Ordinal == -1);
		if (!detail.HasUseDefaultDelay || detail.DirectDetails.Count != 1) throw new InvalidDataException("Incomplete attack slot.");
		controller.UseDefaultDelay = detail.UseDefaultDelay; controller.AttackDetail = ReadDetail(tree.PrefabId, detail.DirectDetails[0]);
	}
	private Skill ReadSkill(int id, SkillSlot source)
	{
		if (!source.BlurEffectsExtracted || !source.ChangeSortDatasExtracted || source.SlowEffect is null || source.ZoomEffect is null || !source.ScaleChangersExtracted) throw new InvalidDataException("Skill extraction markers are required.");
		if (!source.SlowEffect.HasTo) throw new InvalidDataException("Missing authored SlowEffect.To; re-extract unit_prefab.");
		var skill = new Skill();
		skill.IsPrincessForm = source.IsPrincessForm;
		skill.ParameterTarget = source.ParameterTarget;
		skill.SkillMotionType = (SkillMotionType)source.SkillMotionType;
		skill.BlackOutTime = source.BlackOutTime;
		skill.BlackoutEndWithMotion = source.BlackoutEndWithMotion;
		skill.CutInSkipTime = source.CutinSkipTime;
		skill.ForceCutinOff = source.ForceCutinOff;
		skill.ForcePlayNoTarget = source.ForcePlayNoTarget;
		skill.ForceComboDamage = source.ForceComboDamage;
		skill.TrackDamageNum = source.TrackDamageNum;
		skill.PauseStopState = source.PauseStopState;
		if (source.ShakeEffects.Count != 0)
		{
			var shakes = new List<ShakeEffect>(source.ShakeEffects.Count);
			foreach (var item in source.ShakeEffects) shakes.Add(Shake(item));
			skill.ShakeEffects = shakes;
		}
		skill.ActionParametersOnPrefab.Capacity = source.Parameters.Count;
		foreach (var sourceParameter in source.Parameters)
		{
			var parameter = new ActionParameterOnPrefab();
			parameter.Visible = sourceParameter.Visible;
			parameter.ActionType = (eActionType)sourceParameter.ActionType;
			parameter.EffectType = (eEffectType)sourceParameter.EffectType;
			parameter.IsExcludedFromBlackOutTarget = sourceParameter.IsExcludedFromBlackoutTarget;
			if (sourceParameter.KnockCurve is { Keys.Count: > 0 } knockCurve)
				parameter.KnockAnimationCurve = PrefabInputs.LoadCurve(knockCurve);
			if (sourceParameter.KnockDownCurve is { Keys.Count: > 0 } knockDownCurve)
				parameter.KnockDownAnimationCurve = PrefabInputs.LoadCurve(knockDownCurve);
			var details = new List<ActionParameterOnPrefabDetail>(sourceParameter.Details.Count);
			foreach (var detail in sourceParameter.Details) details.Add(ReadDetail(id, detail));
			parameter.Details = details;
			skill.ActionParametersOnPrefab.Add(parameter);
		}
		if (source.Effects.Count != 0)
		{
			var effects = new List<NormalSkillEffect>(source.Effects.Count);
			foreach (var effect in source.Effects) effects.Add(ReadEffect(id, effect));
			skill.SkillEffects = effects;
		}
		foreach (var child in source.OverrideSkills) skill.OverrideSkillList.Add(ReadSkill(id, child));
		var movies = new List<Elements.PrincessSkillMovieData>(source.PrincessSkillMovieData.Count);
		foreach (var movie in source.PrincessSkillMovieData)
			movies.Add(new Elements.PrincessSkillMovieData { UseFade = movie.UseFade, FadeStartTime = movie.FadeStartTime, FadeDuration = movie.FadeDuration });
		skill.PrincessSkillMovieDataList = movies;
		if (source.BlurEffects.Count != 0)
		{
			var blurs = new List<BlurEffect.BlurEffectData>(source.BlurEffects.Count);
			foreach (var blur in source.BlurEffects)
				blurs.Add(new BlurEffect.BlurEffectData { StartTime = blur.StartTime, Value = blur.Value, StartDuration = blur.StartDuration, Duration = blur.Duration, EndDuration = blur.EndDuration });
			skill.BlurEffects = blurs;
		}
		var sorts = new List<Elements.ChangeSortOrderData>(source.ChangeSortDatas.Count);
		foreach (var sort in source.ChangeSortDatas)
			sorts.Add(new Elements.ChangeSortOrderData { SortType = (Elements.ChangeSortOrderData.eSortType)sort.SortType, Time = sort.Time });
		skill.ChangeSortDatas = sorts;
		var slow = source.SlowEffect;
		skill.SlowEffect.Enable = slow.Enable;
		skill.SlowEffect.StartDelay = slow.StartDelay;
		skill.SlowEffect.StartDuration = slow.StartDuration;
		skill.SlowEffect.Duration = slow.Duration;
		skill.SlowEffect.EndDuration = slow.EndDuration;
		skill.SlowEffect.To = slow.To;
		var zoom = source.ZoomEffect;
		skill.ZoomEffect.Enable = zoom.Enable;
		skill.ZoomEffect.ConsiderScreenSize = zoom.ConsiderScreenSize;
		skill.ZoomEffect.StartDelay = zoom.StartDelay;
		skill.ZoomEffect.StartDuration = zoom.StartDuration;
		skill.ZoomEffect.Duration = zoom.Duration;
		skill.ZoomEffect.EndDuration = zoom.EndDuration;
		skill.ZoomEffect.To = zoom.To;
		skill.ZoomEffect.ZoomTarget = (eZoomTarget)zoom.ZoomTarget;
		skill.ZoomEffect.OffsetY = zoom.OffsetY;
		skill.ZoomEffect.OffsetX = zoom.OffsetX;
		skill.ZoomEffect.UseYBottom = zoom.UseYBottom;
		skill.ZoomEffect.StartEasingType = (CustomEasing.eType)zoom.StartEasingType;
		skill.ZoomEffect.EndEasingType = (CustomEasing.eType)zoom.EndEasingType;
		skill.ZoomEffect.BoneName = inputs.RequireLogicBone(zoom.BoneName);
		foreach (var plual in zoom.ZoomEffectList)
		{
			var target = new BattleDefine.ZoomEffectPlual
			{
				StartDuration = plual.StartDuration,
				Duration = plual.Duration,
				To = plual.To,
				OffsetX = plual.OffsetX,
				OffsetY = plual.OffsetY,
				ZoomTarget = (eZoomTarget)plual.ZoomTarget,
				StartEasingType = (CustomEasing.eType)plual.StartEasingType,
				UseYBottom = plual.UseYBottom,
				BoneName = inputs.RequireLogicBone(plual.BoneName)
			};
			skill.ZoomEffect.ZoomEffectList.Add(target);
		}
		var changers = new List<ScaleChanger>(source.ScaleChangers.Count);
		foreach (var changer in source.ScaleChangers)
			changers.Add(new ScaleChanger { Time = changer.Time, Scale = changer.Scale, Duration = changer.Duration, Easing = (CustomEasing.eType)changer.Easing });
		skill.ScaleChangers = changers;
		return skill;
	}
	private ActionParameterOnPrefabDetail ReadDetail(int id, ActionDetail source)
	{
		if (!source.EffectsExtracted) throw new InvalidDataException("Action effect extraction marker is required.");
		var detail = new ActionParameterOnPrefabDetail { Visible = source.Visible, ActionId = source.ActionId };
		foreach (var item in source.ExecTimes) detail.ExecTimeForPrefab.Add(new ActionExecTime { Time = item.Time, DamageNumType = (eDamageEffectType)item.DamageNumType, Weight = item.Weight, DamageNumScale = item.DamageNumScale });
		foreach (var item in source.ExecTimeCombos) detail.ExecTimeCombo.Add(new ActionExecTimeCombo { StartTime = item.StartTime, OffsetTime = item.OffsetTime, Weight = item.Weight, Count = item.Count, InterporationType = (Elements.Battle.Core.eComboInterporationType)item.InterpolationType, Curve = PrefabInputs.LoadCurve(item.Curve ?? new Curve()) });
		var actionEffects = new List<NormalSkillEffect>(source.ActionEffects.Count);
		foreach (var effect in source.ActionEffects) actionEffects.Add(ReadEffect(id, effect));
		detail.ActionEffectList = actionEffects;
		var subEffects = new List<NormalSkillEffect>(source.ActionSubEffects.Count);
		foreach (var effect in source.ActionSubEffects) subEffects.Add(ReadEffect(id, effect));
		detail.ActionSubEffectList = subEffects;
		return detail;
	}
	private NormalSkillEffect ReadEffect(int id, SkillEffect source)
	{
		var effect = new NormalSkillEffect
		{
			IsReaction = source.IsReaction,
			TargetActionIsReflexive = source.TargetActionIsReflexive,
			TargetActionIndex = source.TargetActionIndex,
			TargetActionId = source.TargetActionId,
			FireActionId = source.FireActionId,
			TargetMotionIndex = source.TargetMotionIndex,
			EffectBehavior = (eEffectBehavior)source.EffectBehavior,
			EffectTarget = (eEffectTarget)source.EffectTarget,
			TargetBone = (eTargetBone)source.TargetBone,
			TrackType = (eTrackType)source.TrackType,
			TrackDimension = (eTrackDimension)source.TrackDimension,
			TargetBoneName = inputs.RequireLogicBone(source.TargetBoneName),
			TrackRotation = source.TrackRotation,
			DestroyOnEnemyDead = source.DestroyOnEnemyDead,
			CenterY = source.CenterY,
			DeltaY = source.DeltaY,
			TrackTarget = source.TrackTarget,
			Height = source.Height,
			AbsoluteFireDistance = source.AbsoluteFireDistance,
			TargetBranchId = source.TargetBranchId,
			FireArmEndTarget = (eEffectTarget)source.FirearmEndTarget,
			FireArmEndTargetBone = (eTargetBone)source.FirearmEndTargetBone,
			IsAbsoluteFireArm = source.IsAbsoluteFirearm,
			PlayWithCutIn = source.PlayWithCutin,
			Prefab = Reference(id, source.Prefab),
			PrefabLeft = Reference(id, source.PrefabLeft),
			ExecTime = source.ExecTimes.ToArray()
		};
		if (source.ShakeEffects.Count != 0)
		{
			var shakes = new List<ShakeEffect>(source.ShakeEffects.Count);
			foreach (var shake in source.ShakeEffects) shakes.Add(Shake(shake));
			effect.ShakeEffects = shakes;
		}
		if (source.FireArmEndEffects.Count != 0)
		{
			var endEffects = new List<SkillEffectBase>(source.FireArmEndEffects.Count);
			foreach (var child in source.FireArmEndEffects) endEffects.Add(ReadEffect(id, child));
			effect.FireArmEndEffects = endEffects;
		}
		return effect;
	}
	private static ShakeEffect Shake(Pcr.Prefab.ShakeEffect source)
	{
		// Serialized input object: constructor is not certified; runtime reset and simulation remain the real mirror bodies.
		var shake = (ShakeEffect)RuntimeHelpers.GetUninitializedObject(typeof(ShakeEffect));
		shake.ShakeType = (ShakeType)source.ShakeType;
		shake.StartTime = source.StartTime;
		shake.Duration = source.Duration;
		shake.TargetMotion = source.TargetMotion;
		shake.StartAmplitude = source.StartAmplitude;
		shake.EndAmplitude = source.EndAmplitude;
		shake.StartFrequency = source.StartFrequency;
		shake.EndFrequency = source.EndFrequency;
		shake.Rotation = source.Rotation;
		return shake;
	}
}
