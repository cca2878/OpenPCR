using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Elements;
using Elements.Battle;
using Elements.Data;

namespace OpenPCR.Host;

public sealed record ArenaUnitHp(string Side, int UnitId, long Hp);
public sealed record ArenaUnitDamage(string Side, int UnitId, long Damage, int Rarity);
public sealed record ArenaWaveSettlement(int WaveNumber, [property: JsonConverter(typeof(JsonStringEnumConverter<eBattleResult>))] eBattleResult Result,
	int RemainTime, ArenaUnitHp[] Hp, ArenaUnitDamage[] Damage) : BattleSettlement
{
	internal override BattleSettlement Copy() => this with { Hp = Hp.ToArray(), Damage = Damage.ToArray() };
}
public sealed record ArenaSeriesOutcome(int AttackerWins, int DefenderWins) : BattleOutcome;

public sealed partial class BattleSession
{
	private int arenaWaveNumber;

	public ArenaWaveSettlement ReadArenaSettlement()
	{
		RequireAvailable();
		var wave = PreparedBattleResultOutput.ReadArena(outputOwner) ?? throw new InvalidOperationException("No completed arena wave.");
		var hp = (UnitHpInfo[])wave.Hp;
		var damage = (UnitDamageInfo[])wave.Damage;
		string Side(long viewer) => viewer == wave.AttackerId ? "attacker" : viewer == wave.DefenderId ? "defender" : throw new InvalidDataException("Unknown arena HP owner.");
		return new(arenaWaveNumber, (eBattleResult)wave.Result, wave.RemainTime, hp.Select(unit => new ArenaUnitHp(Side(unit.viewer_id), unit.unit_id, unit.hp)).ToArray(),
			damage.Select((unit, index) => new ArenaUnitDamage(index < wave.AttackerDamageCount ? "attacker" : "defender", unit.unit_id, unit.damage, unit.rarity)).ToArray());
	}

	private static void BindArenaStage(UserData account, TempData temp, BattleDefinition definition, PreparedArenaRoster wave)
	{
		bool grand = wave.Category == eBattleCategory.GRAND_ARENA;
		var parameters = (ArenaParametersBase)RuntimeHelpers.GetUninitializedObject(grand ? typeof(GrandArenaParameters) : typeof(ArenaParameters));
		parameters.Seed = definition.Scene.Seed;
		parameters.BattleViewerId = 2;
		if (parameters is ArenaParameters normal)
		{
			var opponent = new ArenaSearchOpponent();
			RuntimeBinding.Set(opponent, nameof(ArenaSearchOpponent.ViewerId), parameters.BattleViewerId);
			normal.SearchOpponent = new List<ArenaSearchOpponent> { opponent };
			normal.SelectedEnemyIndex = 0;
		}
		RuntimeBinding.Set(account, grand ? nameof(UserData.GrandArenaParameters) : nameof(UserData.ArenaParameters), parameters);
		temp.DamageTpModifier = new TempData.DamageTpReduceData { TeamLevel = definition.Account.TeamLevel, EnemyTeamLevel = wave.DefenderTeamLevel };
	}
}
