using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Up to five slots in deck order. Null preserves an empty slot.</summary>
public sealed class BattleParty
{
	public IReadOnlyList<BattleCharacter?> Slots { get; }
	public int? SupportSlot { get; }
	public RawSupportUnit? Support { get; }
	public BattleParty(params BattleCharacter?[] slots) : this(slots, null, null) { }
	private BattleParty(BattleCharacter?[] slots, int? slot, RawSupportUnit? support)
	{
		ArgumentNullException.ThrowIfNull(slots);
		if (slots.Length > 5) throw new InvalidDataException("A party has at most five slots.");
		var ordered = new BattleCharacter?[5];
		slots.CopyTo(ordered, 0);
		Slots = Array.AsReadOnly(ordered); SupportSlot = slot; Support = support;
	}
	/// <summary>JSON form: the slots, and the zero-based support slot with its support record.</summary>
	[JsonConstructor]
	private BattleParty(IReadOnlyList<BattleCharacter?> slots, int? supportSlot = null, RawSupportUnit? support = null) : this(slots?.ToArray()!, null, null)
	{
		if (supportSlot.HasValue != support is not null) throw new InvalidDataException("SupportSlot and Support must be given together.");
		if (support is not null)
		{
			var party = WithSupport(supportSlot!.Value, support);
			SupportSlot = party.SupportSlot; Support = party.Support;
		}
	}
	/// <summary>Reserve an empty slot (zero based) for the selected training-ground support.</summary>
	public BattleParty WithSupport(int index, RawSupportUnit support)
	{
		ArgumentNullException.ThrowIfNull(support);
		if (support.Id <= 1 || Characters.Any(c => c.Id == support.Id)) throw new InvalidDataException("Invalid or repeated support identity.");
		if ((uint)index >= 5 || Slots[index] is not null || SupportSlot.HasValue) throw new InvalidDataException("Support needs one empty party slot.");
		return new(Slots.ToArray(), index, support);
	}
	internal IEnumerable<BattleCharacter> Characters => Slots.OfType<BattleCharacter>();
	internal BattleParty Map(Func<BattleCharacter, BattleCharacter> map) => new(Slots.Select(u => u is null ? null : map(u)).ToArray(), SupportSlot, Support);
	internal int[] Deck => Slots.Select((unit, index) => index == SupportSlot ? 1 : unit?.Id ?? 0).ToArray();
	internal BattleParty Copy() => new(Slots.Select(u => u?.Copy()).ToArray(), SupportSlot, Support is { } s ? s with
	{
		UnionBurstLevels = s.UnionBurstLevels.ToArray(),
		MainSkillLevels = s.MainSkillLevels.ToArray(),
		ExSkillLevels = s.ExSkillLevels.ToArray(),
		EquipSlots = s.EquipSlots.ToArray(),
		UniqueEquipSlots = s.UniqueEquipSlots.ToArray(),
		ExEquipSlots = s.ExEquipSlots?.Select(e => e with { SubStatus = e.SubStatus?.ToArray() }).ToArray(),
		CbExEquipSlots = s.CbExEquipSlots?.Select(e => e with { SubStatus = e.SubStatus?.ToArray() }).ToArray()
	} : null);
	internal static BattleParty FromDeck(int[] ids, IReadOnlyDictionary<int, WireUnit> owned, RawSupportUnit? support = null)
	{
		if (ids is not { Length: 5 } || ids.Count(id => id == 1) != (support is null ? 0 : 1))
			throw new InvalidDataException("A v2 party requires five slots and a matching support marker and support record.");
		var slots = new BattleCharacter?[5];
		for (int i = 0; i < slots.Length; i++)
		{
			if (ids[i] is 0 or 1) continue;
			if (!owned.TryGetValue(ids[i], out var unit)) throw new InvalidDataException("Party unit is not supplied: " + ids[i]);
			slots[i] = BattleCharacter.FromUnit(unit, includeBonus: false);
		}
		var party = new BattleParty(slots);
		return support is null ? party : party.WithSupport(Array.IndexOf(ids, 1), support);
	}
}
