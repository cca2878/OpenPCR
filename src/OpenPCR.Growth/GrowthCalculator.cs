using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Elements;

namespace OpenPCR.Growth;

/// <summary>Native parameter producers with explicit account and database inputs.</summary>
public sealed partial class GrowthCalculator : IDisposable
{
	private GrowthInputs input;
	private GrowthMasterData master;
	private GrowthInputs ActiveInput => input ?? throw new ObjectDisposedException(nameof(GrowthCalculator));
	internal static readonly string[] Columns = { "hp", "atk", "def", "magic_str", "magic_def", "physical_critical", "magic_critical", "dodge", "life_steal", "wave_hp_recovery", "wave_energy_recovery", "physical_penetrate", "magic_penetrate", "energy_recovery_rate", "hp_recovery_rate", "energy_reduce_rate", "accuracy" };
	internal static readonly string[] GrowthColumns = Columns.Select(column => column + "_growth").ToArray();
	internal static readonly string[] Fields = { "Hp", "Atk", "Def", "MagicStr", "MagicDef", "PhysicalCritical", "MagicCritical", "Dodge", "LifeSteal", "WaveHpRecovery", "WaveEnergyRecovery", "PhysicalPenetrate", "MagicPenetrate", "EnergyRecoveryRate", "HpRecoveryRate", "EnergyReduceRate", "Accuracy" };
	internal static readonly string[] ShortFields = { "Hp", "Atk", "Def", "Matk", "Mdef", "Crt", "Mcrt", "Dodge", "LifeSteal", "Hrec", "Erec", "Pnt", "Mpnt", "ErecRate", "HrecRate", "EredRate", "Accuracy" };
	public GrowthCalculator(GrowthInputs input, Microsoft.Data.Sqlite.SqliteConnection database, string masterVersion)
	{
		ArgumentNullException.ThrowIfNull(input);
		input.Validate();
		this.input = input;
		if (masterVersion != input.MasterVersion) throw new InvalidDataException("Growth input/masterdata version differs.");
		master = new GrowthMasterData(database);
	}
	public void Dispose() { input = null!; master = null!; }
	private UnitData PrepareOwnedGrowth(int originalUnitId)
	{
		var unique = (ActiveInput.Units.TryGetValue(originalUnitId, out var raw) ? raw : throw new KeyNotFoundException("Unit is not in the growth inputs: " + originalUnitId)).ToNative();
		AddCharaStoryBonusParamEachUnit(unique);
		CalcParamAndSkill(unique);
		return unique;
	}
	public PreparedUnit CalculateUnit(int originalUnitId, bool isClanSupportOrReplay = false)
		=> PrepareUnitProducts(PrepareOwnedGrowth(originalUnitId), isClanSupportOrReplay);
	[global::OpenPCR.Migration("f82cbefa-7d30-45ed-8ea9-19441f60a942")]
	private PreparedUnit PrepareUnitProducts(UnitData unique, bool isClanSupportOrReplay)
	{
		int originalUnitId = unique.Id;
		var limited = Limited(unique, isClanSupportOrReplay);
		// Login state keeps the original identity; UnitUiCtrl.Initialize applies the rarity-6 conversion.
		int battleId = Conversion(originalUnitId, unique.UnitRarity);
		var metadata = master.Require("unit_data", ("unit_id", battleId));
		int prefabId = metadata.Int("prefab_id");
		return new PreparedUnit(unique, limited, Prepare(unique, true), Prepare(limited, true), prefabId, isClanSupportOrReplay);
	}
	/// <summary>UnitParameter.UpdateLimitedUnitData applies the clan-battle level rule before syncing skills and recalculating parameters.</summary>
	[global::OpenPCR.Migration("7db58eda-3b0c-483d-a411-ac3809b69fe9")]
	private UnitData Limited(UnitData unique, bool isClanSupportOrReplay)
	{
		var limited = CopyForGrowth(unique);
		int level = unique.UnitLevel;
		if (!ActiveInput.ConnectRankForClanBattle && !isClanSupportOrReplay)
			level = Math.Min(level, ActiveInput.TeamLevel);
		limited.SetExEquipSlot(new List<ExtraEquipSlot>(unique.CbExEquipSlot));
		limited.SetUnitLevel(level);
		var ub = limited.UnionBurst[0];
		ub.SetSkillLevel(level);
		for (int i = 0; i < Math.Min(limited.MainSkill.Count, 2); i++) Sync(limited.MainSkill[i]);
		if (limited.ExSkill.Count > 0) Sync(limited.ExSkill[0]);
		void Sync(SkillLevelInfo skill) => skill.SetSkillLevel(skill.SkillLevel >= 1 ? level : Math.Min(skill.SkillLevel, level));
		CalcParamAndSkill(limited);
		return limited;
	}
	/// <summary>
	/// UpdateLimitedUnitData on the copy MightConvertRarity6Unit makes of <paramref name="unique"/>: the copy carries the
	/// converted identity, so the refresh runs on that identity. Null when the unit has no rarity-6 conversion.
	/// </summary>
	public (UnitData Limited, OpenPCR.PreparedUnitInputs Inputs)? CalculateConvertedLimited(UnitData unique, bool isClanSupportOrReplay)
	{
		int converted = Conversion(unique.Id, unique.UnitRarity);
		if (converted == (int)unique.Id) return null;
		var copy = CopyForGrowth(unique); copy.SetId(converted);
		var limited = Limited(copy, isClanSupportOrReplay);
		return (limited, Prepare(limited, true));
	}
	internal int Original(int id)
	{
		if ((unchecked((uint)(id - 170300)) >> 2) >= 0x979U) return id;
		return master.Find("unit_conversion", "unit_id", id)?.Int("original_unit_id") ?? id;
	}
	internal int Conversion(int id, int rarity)
	{
		if (rarity < 6) return id;
		var row = master.Find("unit_conversion", "original_unit_id", id);
		return row?.Int("unit_id") ?? id;
	}
	internal int Rarity(UnitData unit) => unit.GetCurrentRarity();
	// UnitUtility.round: truncate, half threshold, relative double epsilon.
	[global::OpenPCR.Migration("d1480b19-a6c6-4216-8e4e-60641e954561")]
	internal static int round(double value)
	{
		int truncated = OpenPCR.NativeNumeric.ToInt32(value);
		bool approximate = Math.Abs(value - (truncated + 0.5)) < Math.Max(1E-14 * Math.Max(Math.Abs(value), Math.Abs(truncated + 0.5)), 2.220446049250313E-16);
		return value - truncated >= 0.5 || approximate ? unchecked(truncated + 1) : truncated;
	}
	[global::OpenPCR.Migration("140ebbd6-217c-435c-a313-279dc344e668")]
	private static double DecimalDouble(float value) => (double)(decimal)value;
	// Native CreateCopyData, before any immutable prepared binding exists.
	internal static UnitData CopyForGrowth(UnitData source) => PreparedParameterProducts.Clone(source);
	internal static SkillLevelInfo Skill(int id, int level, int slot = 0)
	{
		var result = new SkillLevelInfo(); result.SetSkillId(id); result.SetSkillLevel(level); result.SetSlotNumber(slot); return result;
	}
	private double Float(GrowthMasterData.Row? row, int type) => row?.Double(Columns[type - 1]) ?? 0;
	[global::OpenPCR.Migration("6440bc6d-d209-4318-a746-563e7e67ca22")]
	[global::OpenPCR.Migration("db32c2aa-b6e8-4137-bc23-6b0361ef94f7")]
	[global::OpenPCR.Migration("0ea7dc31-89f5-48a6-8000-69cc16817484")]
	internal int CalcUnitBaseParameter(int type, int id, int level, int rarity, int rank)
	{
		if (type is < 1 or > 17) return 0;
		id = Original(id);
		double promotion = rank > 1 ? master.Require("unit_promotion_status", "unit_id", id, "promotion_level", rank).Float(Columns[type - 1]) : 0;
		var row = master.Find("unit_rarity", "unit_id", id, "rarity", rarity);
		double growth = row?.Double(GrowthColumns[type - 1]) ?? 0;
		double initial = Float(row, type);
		double rankGrowth = type <= 6 ? growth * rank : 0;
		return round(promotion + (growth * level + initial) + rankGrowth + DecimalDouble((float)Float(master.Find("promotion_bonus", "unit_id", id, "promotion_level", rank), type)));
	}
	[global::OpenPCR.Migration("310fbd56-3859-4bf5-8716-7e62edf6fef9")]
	internal int calcUnitBaseParameterWithoutPromotionBonusRank(int type, int id, int level, int rarity, int rank)
	{
		if (type is < 1 or > 17) return 0;
		id = Original(id);
		int v = rank + 1; bool has;
		do { has = master.Find("promotion_bonus", "unit_id", id, "promotion_level", v - 2) is not null; --v; } while (has);
		double promotion = v >= 2 ? master.Require("unit_promotion_status", "unit_id", id, "promotion_level", v).Float(Columns[type - 1]) : 0;
		var row = master.Find("unit_rarity", "unit_id", id, "rarity", rarity);
		double growth = row?.Double(GrowthColumns[type - 1]) ?? 0;
		double initial = Float(row, type);
		double rankGrowth = type <= 6 ? growth * v : 0;
		return round(promotion + (growth * level + initial) + rankGrowth);
	}
	[global::OpenPCR.Migration("e32a5b22-a77c-46bb-9908-159e8ce7a0ab")]
	private double calcEquipParameterWithoutUniqueEquip(int type, List<EquipSlot>? slots)
	{
		double sum = 0;
		if (slots is null) return sum;
		string column = Columns[type - 1];
		for (int i = 0; i < slots.Count; i++)
		{
			var slot = slots[i];
			if (!slot.IsSlot || (int)slot.Id == 999999) continue;
			var row = master.Find("equipment_data", "equipment_id", slot.Id);
			if (row is null) continue;
			double baseValue = DecimalDouble(row.Float(column));
			var rate = master.Find("equipment_enhance_rate", "equipment_id", slot.Id);
			double enhancement = rate is null ? 0 : DecimalDouble(rate.Float(column)) * (int)slot.EnhancementLevel;
			// Parentheses follow the three FADD D instructions, not an associative sum.
			sum = sum + (baseValue + Math.Ceiling(enhancement));
		}
		return sum;
	}
	[global::OpenPCR.Migration("b200e24d-37af-4e38-a43c-46352bbe7940")]
	[global::OpenPCR.Migration("3a17358c-938b-4f01-b3f4-aca3d4bf6030")]
	[global::OpenPCR.Migration("7edb0ff9-64ea-477e-9bbd-52a71e2d31b9")]
	[global::OpenPCR.Migration("a03e1365-59fb-4cf5-b593-b46b8112f7a4")]
	[global::OpenPCR.Migration("d7047c7d-8155-4a20-8f07-65ebae539e4f")]
	internal int CalcEquipParameter(int type, UnitData unit)
	{
		double sum = calcEquipParameterWithoutUniqueEquip(type, unit.EquipSlot);
		var uniqueSlots = unit.UniqueEquipSlot;
		if (uniqueSlots is not null)
		{
			string column = Columns[type - 1];
			for (int slotIndex = 0; slotIndex < uniqueSlots.Count; slotIndex++)
			{
				var slot = uniqueSlots[slotIndex];
				if (!slot.IsSlot || (int)slot.Id == 999999) continue;
				int id = slot.Id, level = slot.EnhancementLevel;
				var row = master.Find("unique_equipment_data", "equipment_id", id);
				if (row is null) continue;
				double baseValue;
				var normal = master.Find("equipment_enhance_rate", "equipment_id", id);
				var segments = master.GroupBy("unique_equip_enhance_rate", "equipment_id", id);
				GrowthMasterData.Row? segment = null;
				if (normal is null)
				{
					int bestMinLv = int.MinValue;
					for (int i = 0; i < segments.Length; i++)
					{
						var candidate = segments[i];
						int minLv = candidate.Int("min_lv");
						if (minLv - 1 <= level && (segment is null || minLv > bestMinLv)) { segment = candidate; bestMinLv = minLv; }
					}
				}
				double addition;
				if (segment is not null)
				{
					if (slotIndex == 0 && slot.IsSpecialized)
						throw new OutOfBoundaryException("Specialized unique equipment");
					// ItemUtil.GetParamFloat prefers ordinary gear and truncates its value before widening.
					var equipment = master.Find("equipment_data", "equipment_id", id) ?? row;
					baseValue = DecimalDouble((float)NativeNumeric.ToInt32(equipment.Float(column)));
					int segmentMinLv = segment.Int("min_lv");
					double start = 0;
					for (int i = 0; i < segments.Length; i++)
					{
						var previous = segments[i];
						int maxLv = previous.Int("max_lv");
						if (maxLv != -1 && maxLv < segmentMinLv)
							start += DecimalDouble(previous.Float(column) * (maxLv - previous.Int("min_lv") + 1));
					}
					float product = segment.Float(column) * (level - segmentMinLv + 1);
					addition = Math.Ceiling(start + DecimalDouble(product));
				}
				else
				{
					baseValue = DecimalDouble(row.Float(column));
					var rate = normal ?? master.Find("unique_equipment_enhance_rate", "equipment_id", id);
					addition = Math.Ceiling(rate is null ? 0 : DecimalDouble(rate.Float(column)) * (level + (normal is null ? -1 : 0)));
				}
				sum = sum + (baseValue + addition);
			}
		}
		return round(sum);
	}
	[global::OpenPCR.Migration("59dab0dc-2ade-4134-839f-1bb603e208c8")]
	private void CalcParamAndSkill(UnitData unit, int? baseLevel = null, int? baseRarity = null, int? baseRank = null)
	{
		var parameter = new UnitParam();
		parameter.SetBaseParam(Status(type => CalcUnitBaseParameter(type, unit.Id, baseLevel ?? (int)unit.UnitLevel, baseRarity ?? Rarity(unit), baseRank ?? (int)unit.PromotionLevel)));
		parameter.SetEquipParam(Status(type => CalcEquipParameter(type, unit)));
		if (unit.ExSkill.Count > 0 && (int)unit.ExSkill[0].SkillLevel > 0)
		{
			var skills = master.Require("unit_skill_data", ("unit_id", unit.Id));
			unit.ExSkill[0].SetSkillId(skills.Int(Rarity(unit) >= 5 ? "ex_skill_evolution_1" : "ex_skill_1"));
		}
		int converted = Conversion(unit.Id, unit.UnitRarity);
		if (converted != (int)unit.Id) SetConversionSkill(unit, converted);
		unit.SetUnitParam(parameter);
	}
	[global::OpenPCR.Migration("674d02c6-f171-4553-a594-dcedaf019bbd")]
	private void SetConversionSkill(UnitData unit, int id)
	{
		var skills = master.Require("unit_skill_data", ("unit_id", id));
		unit.UnionBurst[0].SetSkillId(skills.Int("union_burst_evolution"));
		if (unit.MainSkill.Count == 0) unit.MainSkill.Add(new SkillLevelInfo());
		if (unit.UniqueEquipSlot1 is { IsSpecialized: true })
			throw new OutOfBoundaryException("Specialized unique equipment on a converted unit");
		unit.MainSkill[0].SetSkillId(skills.Int("main_skill_evolution_1"));
		unit.MainSkill[0].SetSlotNumber(0);
		if (unit.MainSkill.Count < 2) unit.MainSkill.Add(new SkillLevelInfo());
		bool second = unit.UniqueEquipSlot2 is { IsSlot: true };
		unit.MainSkill[1].SetSkillId(skills.Int(second ? "main_skill_evolution_2" : "main_skill_2"));
		unit.MainSkill[1].SetSlotNumber(1);
		if (unit.ExSkill.Count == 0) unit.ExSkill.Add(new SkillLevelInfo());
		unit.ExSkill[0].SetSkillId(skills.Int("ex_skill_evolution_1"));
		unit.ExSkill[0].SetSlotNumber(0);
	}
	[global::OpenPCR.Migration("76ad03ac-041e-42d7-8073-369497cd0ccc")]
	[global::OpenPCR.Migration("c7b5d57a-2cf2-4203-8bff-4c9b4285a8f1")]
	[global::OpenPCR.Migration("3df38844-e0ae-4648-b1f0-8a3903af2661")]
	private void AddCharaStoryBonusParamEachUnit(UnitData unit)
	{
		unit.SetBonusParam(null!);
		int chara = (int)unit.Id / 100;
		foreach (var story in ViewedStories())
		{
			if (System.Array.IndexOf(story.Charas, chara) < 0) { story.Failure?.Throw(); continue; }
			var row = story.Row;
			for (int i = 1; i <= 5; i++)
			{
				int type = row.Int("status_type_" + i), value = row.Int("status_rate_" + i);
				if (type == 0 || value < 1) continue;
				if (unit.BonusParam is null) unit.SetBonusParam(new StatusParamShort());
				if (type is < 1 or > 17) continue;
				long old = ReadStatus(unit.BonusParam!, type, true);
				var property = typeof(StatusParamShort).GetProperty(ShortFields[type - 1])!;
				RuntimeBinding.Set(unit.BonusParam!, property.Name, RuntimeBinding.Wrap(type == 1 ? unchecked(old + value) : unchecked((int)old + value), property.PropertyType));
			}
		}
	}
	/// <summary>A viewed story row with the chara_id_1..20 values read in column order, up to the first column that fails to read.</summary>
	private sealed record ViewedStory(GrowthMasterData.Row Row, int[] Charas, ExceptionDispatchInfo? Failure);
	private static readonly string[] CharaColumns = Enumerable.Range(1, 20).Select(i => "chara_id_" + i).ToArray();
	private ViewedStory[]? viewedStories;
	/// <summary>
	/// ViewingStoryIdList rows, read once per calculator in list order. A unit matches a row when its chara appears before the
	/// failing column; otherwise that column's error is raised where the per-unit column scan would have raised it.
	/// </summary>
	private ViewedStory[] ViewedStories()
	{
		if (viewedStories is not null) return viewedStories;
		var stories = new List<ViewedStory>();
		foreach (int id in ActiveInput.ReadStoryIds)
		{
			var row = master.Find("chara_story_status", ("story_id", id));
			if (row is null) continue;
			var charas = new List<int>(CharaColumns.Length); ExceptionDispatchInfo? failure = null;
			foreach (string column in CharaColumns)
			{
				try { charas.Add(row.Int(column)); }
				catch (Exception error) { failure = ExceptionDispatchInfo.Capture(error); break; }
			}
			stories.Add(new(row, charas.ToArray(), failure));
		}
		return viewedStories = stories.ToArray();
	}
	internal static StatusParam Status(Func<int, long> value)
	{
		var result = new StatusParam();
		result.SetHp(value(1));
		result.SetAtk(checked((int)value(2)));
		result.SetDef(checked((int)value(3)));
		result.SetMagicStr(checked((int)value(4)));
		result.SetMagicDef(checked((int)value(5)));
		result.SetPhysicalCritical(checked((int)value(6)));
		result.SetMagicCritical(checked((int)value(7)));
		result.SetDodge(checked((int)value(8)));
		result.SetLifeSteal(checked((int)value(9)));
		result.SetWaveHpRecovery(checked((int)value(10)));
		result.SetWaveEnergyRecovery(checked((int)value(11)));
		result.SetPhysicalPenetrate(checked((int)value(12)));
		result.SetMagicPenetrate(checked((int)value(13)));
		result.SetEnergyRecoveryRate(checked((int)value(14)));
		result.SetHpRecoveryRate(checked((int)value(15)));
		result.SetEnergyReduceRate(checked((int)value(16)));
		result.SetAccuracy(checked((int)value(17)));
		return result;
	}
	internal static long ReadStatus(object value, int type, bool shortNames = false)
	{
		if (value is StatusParam param)
			return type switch
			{
				1 => param.Hp,
				2 => param.Atk,
				3 => param.Def,
				4 => param.MagicStr,
				5 => param.MagicDef,
				6 => param.PhysicalCritical,
				7 => param.MagicCritical,
				8 => param.Dodge,
				9 => param.LifeSteal,
				10 => param.WaveHpRecovery,
				11 => param.WaveEnergyRecovery,
				12 => param.PhysicalPenetrate,
				13 => param.MagicPenetrate,
				14 => param.EnergyRecoveryRate,
				15 => param.HpRecoveryRate,
				16 => param.EnergyReduceRate,
				17 => param.Accuracy,
				_ => throw new IndexOutOfRangeException()
			};
		if (value is StatusParamShort shortParam)
			return type switch
			{
				1 => shortParam.Hp,
				2 => shortParam.Atk,
				3 => shortParam.Def,
				4 => shortParam.Matk,
				5 => shortParam.Mdef,
				6 => shortParam.Crt,
				7 => shortParam.Mcrt,
				8 => shortParam.Dodge,
				9 => shortParam.LifeSteal,
				10 => shortParam.Hrec,
				11 => shortParam.Erec,
				12 => shortParam.Pnt,
				13 => shortParam.Mpnt,
				14 => shortParam.ErecRate,
				15 => shortParam.HrecRate,
				16 => shortParam.EredRate,
				17 => shortParam.Accuracy,
				_ => throw new IndexOutOfRangeException()
			};
		object scalar = value.GetType().GetProperty((shortNames ? ShortFields : Fields)[type - 1])!.GetValue(value)!;
		return type == 1 ? (long)scalar : (int)scalar;
	}
	[global::OpenPCR.Migration("1317cb8e-2d4a-4a00-b067-d1f6b457d5ce")]
	private int HighRarityParameter(UnitData unit, int type)
	{
		var slots = unit.UnlockRarity6Item;
		if (slots is null || Rarity(unit) != 5) return 0;
		int sum = 0;
		for (int slot = 1; slot <= 3; slot++)
		{
			int level = slot == 1 ? slots.Slot1 : slot == 2 ? slots.Slot2 : slots.Slot3;
			if (level < 1) continue;
			var row = master.Require("unlock_rarity_6", "unit_id", unit.Id, "slot_id", slot, "unlock_level", unchecked((byte)level));
			sum = unchecked(sum + row.Int(Columns[type - 1]));
		}
		return sum;
	}
	[global::OpenPCR.Migration("f6180de6-b239-48ba-8b8e-55951889ad06")]
	private int Unlock(UnitData unit, int type)
	{
		var slots = unit.UnlockRarity6Item;
		if (slots is null || Rarity(unit) != 5) return 0;
		int sum = 0;
		for (int slot = 1; slot <= 3; slot++)
		{
			int level = slot == 1 ? slots.Slot1 : slot == 2 ? slots.Slot2 : slots.Slot3;
			var row = master.Find("unlock_rarity_6", "unit_id", unit.Id, "slot_id", slot, "unlock_level", unchecked((byte)level));
			if (row is not null) sum = unchecked(sum + row.Int(Columns[type - 1]));
		}
		return sum;
	}
	[global::OpenPCR.Migration("5c424408-6260-4525-9926-abfddcd5f44d")]
	[global::OpenPCR.Migration("322aeda4-fe9c-4d17-b3b7-2fb08fb16534")]
	[global::OpenPCR.Migration("356d371d-a5c0-4cc5-bdb7-6842d187d9bb")]
	[global::OpenPCR.Migration("031b49ae-23f0-4ee0-b46c-5404e8e3098e")]
	[global::OpenPCR.Migration("a324da66-151e-4dd2-a531-28c8a2f07ef1")]
	[global::OpenPCR.Migration("7b2955f3-a86c-4035-a9c9-da25df8487d4")]
	[global::OpenPCR.Migration("8c985a12-55eb-4b34-963b-8950399ccdea")]
	[global::OpenPCR.Migration("6309f48f-f5f8-4dc2-934a-59447354ae96")]
	[global::OpenPCR.Migration("86079df8-b2d0-42ec-9b61-d8189e70ba97")]
	[global::OpenPCR.Migration("8144b9e1-cb50-4c0c-a66b-dab410392503")]
	[global::OpenPCR.Migration("0a6c4301-ffaf-4d7b-be16-69e4abb0021e")]
	[global::OpenPCR.Migration("daae5e4a-1170-411f-bf89-a7b2e3d61693")]
	[global::OpenPCR.Migration("5077b6e1-85fe-4dfb-88f1-32aa4af1065a")]
	[global::OpenPCR.Migration("af57c2cf-f915-423a-98da-a9166da81415")]
	[global::OpenPCR.Migration("8d998ab1-f4d6-4619-ad3d-d61459f2b54e")]
	[global::OpenPCR.Migration("6af576e7-2a45-454d-b52b-b4432238a004")]
	[global::OpenPCR.Migration("8f31973c-fe18-445e-905c-5fee01fb57d0")]
	[global::OpenPCR.Migration("458776ef-c5ae-4a26-9957-816dc2a0dc98")]
	[global::OpenPCR.Migration("545ab656-a114-480c-8dc8-891c453045ad")]
	[global::OpenPCR.Migration("e863750c-e106-4c0f-8a5b-078e6cf3cb3c")]
	[global::OpenPCR.Migration("a368ad2b-be00-42cb-9051-604554059309")]
	[global::OpenPCR.Migration("0c4c9f6d-8edf-43b9-a2fa-27c2092e700d")]
	[global::OpenPCR.Migration("d6eb65b3-0a10-49ac-b4f1-5c015405537c")]
	[global::OpenPCR.Migration("68424fe3-9b81-4ab4-ba1e-bf971ecf6734")]
	[global::OpenPCR.Migration("82cde2b0-7d68-4b4f-9d56-073f8d6bd0d1")]
	[global::OpenPCR.Migration("58fb99f6-2702-410c-a2a1-b4658c21d885")]
	internal long GetTotalParam(UnitData unit, int type)
	{
		long sum = unchecked(ReadStatus(unit.UnitParam.BaseParam, type) + ReadStatus(unit.UnitParam.EquipParam, type));
		if (unit.BonusParam is not null) sum = unchecked(sum + ReadStatus(unit.BonusParam, type, true));
		sum = unchecked(sum + Unlock(unit, type));
		if (type != 1) sum = unchecked((int)sum);
		if (unit.ExEquipSlot is not null)
		{
			int addition = 0;
			for (int slot = 0; slot < 3; slot++)
			{
				int ex = getEquipmentParam(unit.ExEquipSlot, slot, type);
				addition = unchecked(addition + (type <= 7 ? OpenPCR.NativeNumeric.ToInt32(Math.Ceiling((double)unchecked(sum * ex) / 10000.0)) : ex));
			}
			sum = type == 1 ? unchecked(sum + addition) : unchecked((int)sum + addition);
		}
		return Math.Max(sum, 0);
	}
	[global::OpenPCR.Migration("47c0dca8-8669-4d17-bf78-63d2bf697eae")]
	internal long CalcUnitParameterForDamagedEnergy(UnitData unit, int type)
	{
		long value = calcUnitBaseParameterWithoutPromotionBonusRank(type, unit.Id, unit.UnitLevel, Rarity(unit), (int)unit.PromotionLevel);
		if (master.Find("promotion_bonus", "unit_id", Original(unit.Id), "promotion_level", (int)unit.PromotionLevel) is null) value += round(calcEquipParameterWithoutUniqueEquip(type, unit.EquipSlot));
		return value + HighRarityParameter(unit, type);
	}
	internal OpenPCR.PreparedUnitInputs Prepare(UnitData unit, bool playable) => new(
		Enumerable.Range(1, 17).Select(type => GetTotalParam(unit, type)).ToArray(),
		playable ? CalcUnitParameterForDamagedEnergy(unit, 1) : GetTotalParam(unit, 1), playable ? CalcUnitParameterForDamagedEnergy(unit, 3) : GetTotalParam(unit, 3), playable ? CalcUnitParameterForDamagedEnergy(unit, 5) : GetTotalParam(unit, 5));
}
