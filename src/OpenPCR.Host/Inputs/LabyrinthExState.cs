using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using Elements;
using Elements.Data;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// EX challenge state at the start of one party: the party index and the client-local records carried between parties.
/// Party 0 starts from <see cref="Initial(string, string, int)"/>; each later party starts from <see cref="FromSettlement"/> of the previous one.
/// Wire-safe values only; no Native private setters are deserialized.
/// </summary>
public sealed record LabyrinthExState(
	[property: JsonRequired] int PartyIndex,
	[property: JsonRequired] LabyrinthExEnemyInput[] Enemies, [property: JsonRequired] LabyrinthExDeadInput[] AlreadyDeadEnemies,
	[property: JsonRequired] LabyrinthExWaveInput[] Waves, [property: JsonRequired] Dictionary<int, LabyrinthExUnitResultInput>[] UnitResults,
	[property: JsonRequired] eBattleClearType[] ClearTypes, [property: JsonRequired, JsonIgnore(Condition = JsonIgnoreCondition.Never)] LabyrinthExContinuousInput[][]? EnemyContinuation)
{
	/// <summary>
	/// Initial party state: one record per quest wave enemy
	/// in order, IdentifyNum from 1, Hp and MaxHp from labyrinth_enemy_parameter.hp, Energy 0, level/rarity/promotion from the
	/// same row; other fields keep the TowerUnit constructor defaults. No previous results.
	/// </summary>
	public static LabyrinthExState Initial(string resources, string masterVersion, int questId)
	{
		ArgumentNullException.ThrowIfNull(resources); ArgumentNullException.ThrowIfNull(masterVersion);
		using var connection = ResourceDatabases.OpenMaster(resources, masterVersion);
		return Initial(new GrowthMasterData(connection), questId);
	}
	internal static LabyrinthExState Initial(GrowthMasterData master, int questId)
	{
		var quest = master.Require("labyrinth_quest_data", ("quest_id", questId));
		var wave = master.Require("labyrinth_wave_group_data", ("wave_group_id", quest.Int("wave_group_id")));
		var enemies = Enumerable.Range(1, 5).Select(i => wave.Int("enemy_id_" + i)).Where(id => id != 0).Select((id, index) =>
		{
			var row = master.Require("labyrinth_enemy_parameter", ("enemy_id", id));
			long hp = row.Long("hp");
			return new LabyrinthExEnemyInput(id, index + 1, hp, 0, Array.Empty<LabyrinthExCounterInput>(), hp, 0,
				row.Int("level"), row.Int("rarity"), row.Int("promotion_level"), 0, null);
		}).ToArray();
		return new(0, enemies, Array.Empty<LabyrinthExDeadInput>(), Array.Empty<LabyrinthExWaveInput>(),
			Array.Empty<Dictionary<int, LabyrinthExUnitResultInput>>(), Array.Empty<eBattleClearType>(), null);
	}
	/// <summary>State for the next party from a completed nonfinal party's settlement.</summary>
	public static LabyrinthExState FromSettlement(LabyrinthExBattleSettlement settlement)
	{
		ArgumentNullException.ThrowIfNull(settlement);
		if (settlement.IsFinalTeam) throw new InvalidOperationException("The settled EX party is final; there is no next party.");
		static LabyrinthExCounterInput[] Counters(IEnumerable<SkillLimitCounter> counters) =>
			counters.Select(c => new LabyrinthExCounterInput(c.skill_id, c.counter)).ToArray();
		return new(settlement.PartyIndex + 1,
			settlement.Enemies.Select(e => new LabyrinthExEnemyInput(e.UnitId, e.IdentifyNum, e.Hp, e.Energy, Counters(e.SkillLimitCounter),
				e.MaxHp, e.SavedHp, e.Level, e.Rarity, e.PromotionLevel, e.EnemyColor,
				e.SkinData is { } skin ? new(skin.IconSkinId, skin.SdSkinId, skin.StillSkinId, skin.MotionId) : null)).ToArray(),
			settlement.AlreadyDeadEnemies.Select(e => new LabyrinthExDeadInput(e.owner_viewer_id, e.unit_id, e.retired, e.hp, e.energy,
				Counters(e.skill_limit_counter), e.damage, e.parts_list.Select(p => new LabyrinthExPartInput(p.parts_id, p.hp)).ToArray())).ToArray(),
			settlement.Waves.Select(w => new LabyrinthExWaveInput(w.wave_num, w.unit_info_list.Select(u =>
				new LabyrinthExWaveUnitInput(u.unit_id, u.owner_viewer_id, u.damage, u.is_alive)).ToArray(), w.remain_time)).ToArray(),
			settlement.UnitResults.Select(r => r.ToDictionary(p => p.Key, p => new LabyrinthExUnitResultInput(p.Value.Hp, p.Value.MaxHp, p.Value.Energy))).ToArray(),
			settlement.ClearTypes.ToArray(), settlement.EnemyContinuation?.Select(w => w.Select(e =>
				new LabyrinthExContinuousInput(e.UnitId, e.IdentifyNum, e.Hp, e.Energy, Counters(e.SkillLimitCounter))).ToArray()).ToArray());
	}

	private static T[] Rows<T>(T[]? rows) => rows is null || rows.Any(row => row is null) ? throw new InvalidDataException("EX arrays and entries must be explicit.") : rows;

	internal LabyrinthExState Copy() => this with
	{
		Enemies = Rows(Enemies).Select(e => e with { SkillLimitCounter = Rows(e.SkillLimitCounter).ToArray() }).ToArray(),
		AlreadyDeadEnemies = Rows(AlreadyDeadEnemies).Select(e => e with { PartsList = Rows(e.PartsList).ToArray(), SkillLimitCounter = Rows(e.SkillLimitCounter).ToArray() }).ToArray(),
		Waves = Rows(Waves).Select(w => w with { UnitInfoList = Rows(w.UnitInfoList).ToArray() }).ToArray(),
		UnitResults = Rows(UnitResults).Select(r => new Dictionary<int, LabyrinthExUnitResultInput>(r)).ToArray(),
		ClearTypes = Rows(ClearTypes).ToArray(),
		EnemyContinuation = EnemyContinuation is null ? null : Rows(EnemyContinuation).Select(w => Rows(w).Select(e => e with { SkillLimitCounter = Rows(e.SkillLimitCounter).ToArray() }).ToArray()).ToArray()
	};

	internal PreparedLabyrinthExContext Prepare(IEnumerable<IEnumerable<int>> parties)
	{
		List<SkillLimitCounter> Counters(LabyrinthExCounterInput[] rows) => Rows(rows).Select(row => new SkillLimitCounter(row.SkillId, row.Counter)).ToList();
		TowerUnit Enemy(LabyrinthExEnemyInput row)
		{
			var unit = new TowerUnit();
			unit.SetUnitId(row.UnitId); unit.SetIdentifyNum(row.IdentifyNum); unit.SetHp(row.Hp); unit.SetEnergy(row.Energy);
			unit.SetSkillLimitCounter(Counters(row.SkillLimitCounter)); unit.SetMaxHp(row.MaxHp); unit.SetSavedHp(row.SavedHp);
			unit.SetLevel(row.Level); unit.SetRarity(row.Rarity); unit.SetPromotionLevel(row.PromotionLevel); unit.SetEnemyColor(row.EnemyColor);
			if (row.SkinData is { } skin)
			{
				var data = new SkinData();
				RuntimeBinding.Set(data, "IconSkinId", skin.IconSkinId); RuntimeBinding.Set(data, "SdSkinId", skin.SdSkinId);
				RuntimeBinding.Set(data, "StillSkinId", skin.StillSkinId); RuntimeBinding.Set(data, "MotionId", skin.MotionId); RuntimeBinding.Set(unit, "SkinData", data);
			}
			return unit;
		}
		DungeonQueryUnit Dead(LabyrinthExDeadInput row) => new(row.OwnerViewerId, row.UnitId, row.Retired, row.Hp, row.Energy,
			Counters(row.SkillLimitCounter).ToArray(), row.Damage, Rows(row.PartsList).Select(part =>
			{
				var data = new PartsInfo(); RuntimeBinding.Set(data, "parts_id", part.PartsId); RuntimeBinding.Set(data, "hp", part.Hp); return data;
			}).ToArray());
		return new(PartyIndex, parties, Rows(Enemies).Select(Enemy), Rows(AlreadyDeadEnemies).Select(Dead),
			Rows(Waves).Select(row => new TowerWaveResultInfo(row.WaveNum, Rows(row.UnitInfoList).Select(unit => new TowerWaveResultUnitInfo(unit.UnitId, unit.OwnerViewerId, unit.Damage, unit.IsAlive)).ToArray(), row.RemainTime)),
			Rows(UnitResults).Select(row => row.ToDictionary(pair => pair.Key, pair => pair.Value is { } value ? new LabyrinthUnitResultInfo(value.Hp, value.MaxHp, value.Energy) : throw new InvalidDataException("Null EX prior unit result."))),
			Rows(ClearTypes), EnemyContinuation is null ? null : Rows(EnemyContinuation).Select(row => Rows(row).Select(unit => new ContinuousUnit(unit.UnitId, unit.IdentifyNum, unit.Hp, unit.Energy, Counters(unit.SkillLimitCounter)))));
	}
}

public sealed record LabyrinthExCounterInput([property: JsonRequired, JsonPropertyName("skill_id")] int SkillId, [property: JsonRequired, JsonPropertyName("counter")] int Counter);
public sealed record LabyrinthExUnitResultInput([property: JsonRequired] long Hp, [property: JsonRequired] long MaxHp, [property: JsonRequired] double Energy);
public sealed record LabyrinthExSkinInput([property: JsonRequired] int IconSkinId, [property: JsonRequired] int SdSkinId,
	[property: JsonRequired] int StillSkinId, [property: JsonRequired] int MotionId);
public sealed record LabyrinthExEnemyInput([property: JsonRequired] int UnitId, [property: JsonRequired] int IdentifyNum,
	[property: JsonRequired] long Hp, [property: JsonRequired] int Energy, [property: JsonRequired] LabyrinthExCounterInput[] SkillLimitCounter,
	[property: JsonRequired] long MaxHp, [property: JsonRequired] long SavedHp, [property: JsonRequired] int Level,
	[property: JsonRequired] int Rarity, [property: JsonRequired] int PromotionLevel, [property: JsonRequired] int EnemyColor,
	[property: JsonRequired, JsonIgnore(Condition = JsonIgnoreCondition.Never)] LabyrinthExSkinInput? SkinData);
// JsonPropertyName keeps the v2 wire names of the records below; v3 documents use the member names.
public sealed record LabyrinthExPartInput([property: JsonRequired, JsonPropertyName("parts_id")] int PartsId, [property: JsonRequired, JsonPropertyName("hp")] long Hp);
public sealed record LabyrinthExDeadInput([property: JsonRequired, JsonPropertyName("owner_viewer_id")] long OwnerViewerId, [property: JsonRequired, JsonPropertyName("unit_id")] int UnitId,
	[property: JsonRequired, JsonPropertyName("retired")] int Retired, [property: JsonRequired, JsonPropertyName("hp")] long Hp, [property: JsonRequired, JsonPropertyName("energy")] int Energy,
	[property: JsonRequired, JsonPropertyName("skill_limit_counter")] LabyrinthExCounterInput[] SkillLimitCounter, [property: JsonRequired, JsonPropertyName("damage")] long Damage,
	[property: JsonRequired, JsonPropertyName("parts_list")] LabyrinthExPartInput[] PartsList);
public sealed record LabyrinthExWaveUnitInput([property: JsonRequired, JsonPropertyName("unit_id")] int UnitId, [property: JsonRequired, JsonPropertyName("owner_viewer_id")] long OwnerViewerId,
	[property: JsonRequired, JsonPropertyName("damage")] long Damage, [property: JsonRequired, JsonPropertyName("is_alive")] int IsAlive);
public sealed record LabyrinthExWaveInput([property: JsonRequired, JsonPropertyName("wave_num")] int WaveNum, [property: JsonRequired, JsonPropertyName("unit_info_list")] LabyrinthExWaveUnitInput[] UnitInfoList,
	[property: JsonRequired, JsonPropertyName("remain_time")] int RemainTime);
public sealed record LabyrinthExContinuousInput([property: JsonRequired] int UnitId, [property: JsonRequired] int IdentifyNum,
	[property: JsonRequired] long Hp, [property: JsonRequired] int Energy, [property: JsonRequired] LabyrinthExCounterInput[] SkillLimitCounter);
