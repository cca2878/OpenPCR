using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// One normal equipment slot in the members of <see cref="RawEquipSlot"/>. <see cref="MaxOr.Max"/> Id is the item the
/// character's rank has at this position; Max EnhancementLevel is the item's highest level, with EnhancementPt the
/// level's total points (0 on an unequipped slot).
/// </summary>
public sealed record EquipmentSlot(MaxOr<int> Id, bool IsSlot, MaxOr<int> EnhancementLevel, int EnhancementPt = 0, int Rank = 0)
{
	[JsonInclude] private JsonElement IsSpecialized { init => GrowthInputValidation.CheckSpecialization(value); }

	public static implicit operator EquipmentSlot(RawEquipSlot slot) => new(slot.Id, slot.IsSlot, slot.EnhancementLevel, slot.EnhancementPt, slot.Rank);
	internal bool HasDeclarations => Id.IsMax || EnhancementLevel.IsMax;
	internal RawEquipSlot ToRaw() => new(Id.Value, IsSlot, EnhancementLevel.Value, EnhancementPt, Rank);
}

/// <summary>
/// One unique equipment slot in the members of <see cref="RawEquipSlot"/>; the position is the unique equipment slot.
/// Max Id is the character's unique equipment for the slot. Level, rank and points are one group: with an explicit
/// Rank, Max EnhancementLevel is the rank's highest level; with Max Rank and an explicit level, Rank is the level's row;
/// with both Max, the rank is the highest the character's level allows (CalcUniqueEquipmentMaxEnhanceRank) at that
/// rank's highest level. While the group holds a Max, EnhancementPt is the level's total points.
/// </summary>
public sealed record UniqueEquipmentSlot(MaxOr<int> Id, bool IsSlot, MaxOr<int> EnhancementLevel, int EnhancementPt = 0)
{
	[JsonInclude] private JsonElement IsSpecialized { init => GrowthInputValidation.CheckSpecialization(value); }

	public MaxOr<int> Rank { get; init; }
	public static implicit operator UniqueEquipmentSlot(RawEquipSlot slot) => new(slot.Id, slot.IsSlot, slot.EnhancementLevel, slot.EnhancementPt) { Rank = slot.Rank };
	internal bool HasDeclarations => Id.IsMax || EnhancementLevel.IsMax || Rank.IsMax;
	internal RawEquipSlot ToRaw() => new(Id.Value, IsSlot, EnhancementLevel.Value, EnhancementPt, Rank.Value);
}

/// <summary>
/// One EX equipment slot in the members of <see cref="RawExEquipSlot"/>; the position is the character's EX category.
/// Max ExEquipmentId is the category's guild-only gold item; Max EnhancementPt is the full points of the item's rarity.
/// Max needs a direct item (SerialId 0).
/// </summary>
public sealed record ExEquipmentSlot(int SerialId, MaxOr<int> ExEquipmentId, MaxOr<int> EnhancementPt, IReadOnlyList<RawExSubStatus>? SubStatus, int AlcesFlag = 0)
{
	public static implicit operator ExEquipmentSlot(RawExEquipSlot slot) => new(slot.SerialId, slot.ExEquipmentId, slot.EnhancementPt, slot.SubStatus, slot.AlcesFlag);
	internal bool HasDeclarations => ExEquipmentId.IsMax || EnhancementPt.IsMax;
	internal RawExEquipSlot ToRaw() => new(SerialId, ExEquipmentId.Value, EnhancementPt.Value, SubStatus, AlcesFlag);
}
