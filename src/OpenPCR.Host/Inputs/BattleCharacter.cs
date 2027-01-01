using System;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>A playable character and its own growth. An unequipped character has empty equipment slots.</summary>
public sealed record BattleCharacter(int Id, int Level, int Rarity, int Rank, CharacterSkills Skills)
{
	[JsonInclude] private int ConnectRank { init => GrowthInputValidation.CheckConnectRank(value); }
	[JsonInclude] private int ConnectRankLimit { init => GrowthInputValidation.CheckConnectRank(value); }

	public int BattleRarity { get; init; }
	public int ExceedStage { get; init; }
	public int ResistStatusId { get; init; }
	public int ResistVariationId { get; init; }
	public RawUnlockRarity6? UnlockRarity6 { get; init; }
	public RawSkin? Skin { get; init; }
	public RawStatusShort? Bonus { get; init; }
	public RawEquipSlot[] Equipment { get; init; } = [];
	public RawEquipSlot[] UniqueEquipment { get; init; } = [];
	public RawExEquipSlot[] ExEquipment { get; init; } = [];
	public RawExEquipSlot[] ClanExEquipment { get; init; } = [];

	internal void Validate()
	{
		if (Id <= 1 || Level <= 0 || Rarity <= 0 || Rank <= 0 || Skills is null)
			throw new InvalidDataException($"Invalid growth or missing skills for character {Id}.");
		Skills.Validate();
		if (Equipment is null || UniqueEquipment is null || ExEquipment is null || ClanExEquipment is null ||
			Equipment.Any(s => s is null) || UniqueEquipment.Any(s => s is null) || ExEquipment.Any(s => s is null) || ClanExEquipment.Any(s => s is null))
			throw new InvalidDataException($"Invalid equipment slots for character {Id}.");
		// Growth reads EX slots 0 to 2 whenever any is given; the server sends three or none.
		if (ExEquipment.Length is not (0 or 3) || ClanExEquipment.Length is not (0 or 3))
			throw new InvalidDataException($"Character {Id} EX equipment lists need three slots or none.");
	}

	/// <summary>The growth inputs of this character.</summary>
	internal RawUnit ToRaw()
	{
		Validate();
		return new(Id, Level, Rarity, BattleRarity, Rank, ExceedStage, ResistStatusId, ResistVariationId, UnlockRarity6,
			Equipment, UniqueEquipment, ExEquipment, ClanExEquipment, Skills.UnionBurst, Skills.Main, Skills.Ex, Skills.Free, Skin);
	}

	/// <summary>Import complete server growth, including the original skill identities, levels and slot order.</summary>
	public static BattleCharacter FromUnit(WireUnit unit) => FromUnit(unit, includeBonus: true);
	internal static BattleCharacter FromUnit(WireUnit unit, bool includeBonus)
	{
		ArgumentNullException.ThrowIfNull(unit);
		if (new[] { unit.UnionBurst, unit.MainSkill, unit.ExSkill, unit.FreeSkill }.Any(list => list is null || list.Any(s => s is null)) ||
			unit.EquipSlot is null || unit.EquipSlot.Any(s => s is null) || unit.UniqueEquipSlot?.Any(s => s is null) == true)
			throw new InvalidDataException($"Missing required skill or equipment entries for character {unit.Id}.");
		if (new[] { unit.ExEquipSlot, unit.CbExEquipSlot }.Any(list => list?.Any(s => s is null || s.SubStatus?.Any(sub => sub is null) == true) == true))
			throw new InvalidDataException($"Invalid EX equipment for character {unit.Id}.");
		var u = BattlePlanner.Unit(unit);
		return new(u.Id, u.UnitLevel, u.UnitRarity, u.PromotionLevel, new CharacterSkills(u.UnionBurst, u.MainSkill, u.ExSkill) { Free = u.FreeSkill })
		{
			BattleRarity = u.BattleRarity,
			ExceedStage = u.ExceedStage,
			ResistStatusId = u.ResistStatusId,
			ResistVariationId = u.ResistVariationId,
			Skin = u.Skin,
			UnlockRarity6 = u.UnlockRarity6,
			Equipment = u.EquipSlots!.ToArray(),
			UniqueEquipment = u.UniqueEquipSlots!.ToArray(),
			ExEquipment = u.ExEquipSlots!.ToArray(),
			ClanExEquipment = u.CbExEquipSlots!.ToArray(),
			Bonus = includeBonus ? BattlePlanner.Bonus(unit.BonusParam) : null
		};
	}

	internal BattleCharacter Copy() => this with
	{
		Equipment = Equipment.ToArray(),
		UniqueEquipment = UniqueEquipment.ToArray(),
		ExEquipment = CopySlots(ExEquipment),
		ClanExEquipment = CopySlots(ClanExEquipment)
	};
	private static RawExEquipSlot[] CopySlots(RawExEquipSlot[] slots) => slots.Select(s => s with { SubStatus = s.SubStatus?.ToArray() }).ToArray();
}
