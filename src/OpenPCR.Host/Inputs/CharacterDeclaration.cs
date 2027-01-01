using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// A <see cref="BattleCharacter"/> written with shorthand: members of type <see cref="MaxOr{T}"/> and
/// <see cref="MaxList{T}"/> accept <see cref="MaxOr.Max"/>, equipment slots may declare single members, and skills may be
/// given as <see cref="SkillLevels"/> instead of entries. <see cref="GrowthResolver.Character"/> expands it into a character;
/// its JSON is the character's JSON with these additions.
/// </summary>
public sealed record CharacterDeclaration(int Id, MaxOr<int> Level, MaxOr<int> Rarity, MaxOr<int> Rank)
{
	[JsonInclude] private int ConnectRank { init => GrowthInputValidation.CheckConnectRank(value); }
	[JsonInclude] private int ConnectRankLimit { init => GrowthInputValidation.CheckConnectRank(value); }

	/// <summary>Explicit skill entries. Give exactly one of Skills and SkillLevels.</summary>
	public CharacterSkills? Skills { get; init; }
	/// <summary>Skill levels whose identities come from the masterdata. Give exactly one of Skills and SkillLevels.</summary>
	public SkillLevels? SkillLevels { get; init; }
	public int BattleRarity { get; init; }
	public MaxOr<int> ExceedStage { get; init; }
	public int ResistStatusId { get; init; }
	public int ResistVariationId { get; init; }
	public RawUnlockRarity6? UnlockRarity6 { get; init; }
	public RawSkin? Skin { get; init; }
	public RawStatusShort? Bonus { get; init; }
	public MaxList<EquipmentSlot> Equipment { get; init; }
	public MaxList<UniqueEquipmentSlot> UniqueEquipment { get; init; }
	public MaxList<ExEquipmentSlot> ExEquipment { get; init; }
	public MaxList<ExEquipmentSlot> ClanExEquipment { get; init; }

	/// <summary>Every declarable member at its maximum. Change a member with <c>with</c>.</summary>
	public static CharacterDeclaration Max(int id) => new(id, MaxOr.Max, MaxOr.Max, MaxOr.Max)
	{
		SkillLevels = new(MaxOr.Max),
		ExceedStage = MaxOr.Max,
		Equipment = MaxOr.Max,
		UniqueEquipment = MaxOr.Max,
		ExEquipment = MaxOr.Max,
		ClanExEquipment = MaxOr.Max
	};

	public static implicit operator CharacterDeclaration(BattleCharacter character)
	{
		ArgumentNullException.ThrowIfNull(character);
		return new(character.Id, character.Level, character.Rarity, character.Rank)
		{
			Skills = character.Skills,
			BattleRarity = character.BattleRarity,
			ExceedStage = character.ExceedStage,
			ResistStatusId = character.ResistStatusId,
			ResistVariationId = character.ResistVariationId,
			UnlockRarity6 = character.UnlockRarity6,
			Skin = character.Skin,
			Bonus = character.Bonus,
			Equipment = character.Equipment.Select(s => (EquipmentSlot)s).ToArray(),
			UniqueEquipment = character.UniqueEquipment.Select(s => (UniqueEquipmentSlot)s).ToArray(),
			ExEquipment = character.ExEquipment.Select(s => (ExEquipmentSlot)s).ToArray(),
			ClanExEquipment = character.ClanExEquipment.Select(s => (ExEquipmentSlot)s).ToArray()
		};
	}

	internal void Validate()
	{
		static bool Positive(MaxOr<int> value) => value.IsMax || value.Value > 0;
		static bool Slots<T>(MaxList<T> slots) where T : class => slots.IsMax || slots.All(s => s is not null);
		if (Id <= 1 || !Positive(Level) || !Positive(Rarity) || !Positive(Rank) || !ExceedStage.IsMax && ExceedStage.Value < 0)
			throw new InvalidDataException($"Invalid growth for character {Id}.");
		if ((Skills is null) == (SkillLevels is null)) throw new InvalidDataException($"Character {Id} needs exactly one of Skills and SkillLevels.");
		if (!Slots(Equipment) || !Slots(UniqueEquipment) || !Slots(ExEquipment) || !Slots(ClanExEquipment))
			throw new InvalidDataException($"Invalid equipment slots for character {Id}.");
	}
}

/// <summary>
/// Levels of the standard skill slots; the identities come from the masterdata (unit_skill_data, evolutions, level variants).
/// A level may be <see cref="MaxOr.Max"/>, the character's level. Null Main and Ex give every slot the UnionBurst level.
/// A slot whose level comes from that default or from Max is left out while the rank has not opened it
/// (unlock_skill_data); a level written for a slot is kept. In Main and Ex, 0 is an unlearned slot.
/// </summary>
public sealed record SkillLevels(MaxOr<int> UnionBurst, IReadOnlyList<MaxOr<int>>? Main = null, IReadOnlyList<MaxOr<int>>? Ex = null)
{
	public IReadOnlyList<MaxOr<int>>? Main { get; init; } = Main is null ? null : Array.AsReadOnly(Main.ToArray());
	public IReadOnlyList<MaxOr<int>>? Ex { get; init; } = Ex is null ? null : Array.AsReadOnly(Ex.ToArray());
	public IReadOnlyList<RawSkill> Free { get; init; } = Array.Empty<RawSkill>();

	internal void Validate()
	{
		static bool Valid(MaxOr<int> level) => level.IsMax || level.Value >= 0;
		if (!Valid(UnionBurst) || Main?.All(Valid) == false || Ex?.All(Valid) == false || Free is null || Free.Any(s => s is null))
			throw new InvalidDataException("Skill levels must be nonnegative or Max, with non-null free skills.");
	}
}
