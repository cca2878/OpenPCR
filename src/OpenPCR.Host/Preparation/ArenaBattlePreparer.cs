using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Detached opening products for one arena wave. This stage does not execute the native battle processor.</summary>
public sealed record PreparedArenaBattle(int WaveNumber, int Category, int SystemId, ePartyType PartyType, int Seed,
	int FrameRate, int TimeLimitSeconds, int Background, int AttackerTeamLevel, int DefenderTeamLevel,
	IReadOnlyList<PreparedArenaUnit> Attackers, IReadOnlyList<PreparedArenaUnit> Defenders, PreparedTeamGrowth Team,
	PreparedAccountGrowth Account, BattleAccountEnvironment Environment, BattleSettings Settings, BattleLogging Logging);

public static class ArenaBattlePreparer
{
	/// <summary>Prepare the next independent party, or null if the supplied ordinary wave results decide the match.</summary>
	public static PreparedArenaBattle? PrepareNext(BattleRequest request, string resources, IReadOnlyList<eBattleResult> completedWaves)
	{
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(completedWaves);
		request.Validate();
		if (!request.IsArena) throw new InvalidDataException("Not an arena request.");
		if (completedWaves.Count > request.Battles.Length) throw new InvalidDataException("More arena results than supplied parties.");
		var score = ArenaMatchScore.FromResults(request.Arena is null ? eBattleCategory.GRAND_ARENA : eBattleCategory.ARENA, completedWaves);
		if (score.Completed) return null;
		int index = score.NextWaveNumber - 1;
		if (index >= request.Battles.Length) throw new InvalidDataException("GrandArena is undecided; supply the third party and its seed.");
		return Prepare(request, resources, index);
	}

	/// <summary>Prepare a JJC or PJJC wave. Index is zero based in Battles, not in the received wave_info_list.</summary>
	public static PreparedArenaBattle Prepare(BattleRequest request, string resources, int index = 0)
	{
		var (input, _) = PrepareInputs(request, resources, index);
		var definition = input.Definition;
		var arena = input.Products.Arena!;
		return new(arena.WaveNumber, (int)arena.Category, arena.SystemId, arena.PartyType, definition.Scene.Seed, 30, (int)definition.Scene.TimeLimit,
			arena.Background, definition.Account.TeamLevel, arena.DefenderTeamLevel, arena.Attackers, arena.Defenders, input.Products.Team, input.Products.Account,
			definition.Account, definition.Settings, definition.Logging);
	}

	/// <summary>Prepare a complete single-use session input and execution settings for one independent wave.</summary>
	public static (PreparedBattleInputs Inputs, BattleExecutionInputs Execution) PrepareInputs(BattleRequest request, string resources, int index = 0)
	{
		ArgumentNullException.ThrowIfNull(request);
		request.Validate();
		if (!request.IsArena) throw new InvalidDataException("Not an arena request.");
		if ((uint)index >= (uint)request.Battles.Length) throw new ArgumentOutOfRangeException(nameof(index));
		using var preparation = BattleSession.BeginPreparation();
		using var database = new ResourceDatabases(resources, request.MasterVersion);
		return Prepare(request, database, index);
	}

	private static (PreparedBattleInputs, BattleExecutionInputs) Prepare(BattleRequest request, ResourceDatabases database, int index)
	{
		var battle = request.Battles[index];
		bool grand = request.GrandArena is not null;
		var opponent = battle.ArenaOpponent!;
		var defense = (grand ? opponent.VersusDeck : opponent.ArenaDeck)!;
		var context = (request.GrandArena ?? request.Arena)!;
		var growth = BattlePlanner.Growth(request.MasterVersion, request.Player, null) with
		{
			EnemyTeam = BattlePlanner.Team(context.Knight, context.Roles ?? Array.Empty<WireUnitRole>())
		};
		using var calculator = new GrowthCalculator(growth, database.Master, request.MasterVersion);
		var attackers = battle.Party.Where(id => id != 0).Select(calculator.PrepareArenaAttacker).ToArray();
		var defenders = PrepareDefenders(calculator, defense);
		var arena = new PreparedArenaRoster(grand ? eBattleCategory.GRAND_ARENA : eBattleCategory.ARENA, index + 1, context.OpponentTeamLevel, attackers, defenders);
		var products = new PreparedBattleProducts(request.MasterVersion, arena, new(calculator.CalculateTeam(), calculator.CalculateTeam(true)),
			calculator.PrepareAccountGrowth(), calculator.PrepareParameters(Array.Empty<int>()));
		database.RequireArenaResources(arena, products.Account);
		var definition = BattlePlanner.ArenaDefinition(request, battle, arena, new GrowthMasterData(database.Master));
		return (new PreparedBattleInputs(definition, products), BattlePlanner.Execution(battle));
	}

	internal static PreparedArenaUnit[] PrepareDefenders(GrowthCalculator calculator, WireUnit[] defense)
	{
		ArenaRequestValidation.CheckDeck(defense);
		return defense.Select(unit => calculator.PrepareArenaDefender(BattlePlanner.Unit(unit), BattlePlanner.Bonus(unit.BonusParam))).ToArray();
	}
}
