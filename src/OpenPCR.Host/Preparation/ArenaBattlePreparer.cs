using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Detached opening products for one arena wave. This stage does not execute the native battle processor.</summary>
public sealed record PreparedArenaBattle : PreparedBattle
{
	internal PreparedArenaBattle(PreparedBattleInputs inputs, BattleExecutionInputs execution) : base(inputs, execution) { }
	private PreparedArenaRoster Roster => Inputs.Products.Arena!;
	public int WaveNumber => Roster.WaveNumber;
	public int Category => (int)Roster.Category;
	public int SystemId => Roster.SystemId;
	public ePartyType PartyType => Roster.PartyType;
	public int Seed => Inputs.Definition.Scene.Seed;
	public int FrameRate => 30;
	public int TimeLimitSeconds => (int)Inputs.Definition.Scene.TimeLimit;
	public int Background => Roster.Background;
	public int AttackerTeamLevel => Environment.TeamLevel;
	public int DefenderTeamLevel => Roster.DefenderTeamLevel;
	public IReadOnlyList<PreparedArenaUnit> Attackers => Roster.Attackers;
	public IReadOnlyList<PreparedArenaUnit> Defenders => Roster.Defenders;
	public PreparedTeamGrowth Team => Inputs.Products.Team;
	public PreparedAccountGrowth Account => Inputs.Products.Account;
	public BattleAccountEnvironment Environment => Inputs.Definition.Account;
	public BattleSettings Settings => Inputs.Definition.Settings;
	public BattleLogging Logging => Inputs.Definition.Logging;
}

public static class ArenaBattlePreparer
{
	/// <summary>Prepare the next independent party, or null if the supplied ordinary wave results decide the match.</summary>
	public static PreparedArenaBattle? PrepareNext(BattleRequest request, string resources, IReadOnlyList<eBattleResult> completedWaves)
	{
		return PrepareNext(AsArena(request), new BattleSimulator(resources, request.MasterVersion), completedWaves);
	}

	private static PreparedArenaBattle? PrepareNext(ArenaChallenge request, BattleSimulator simulator, IReadOnlyList<eBattleResult> completedWaves)
	{
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(completedWaves);
		request.Validate();
		if (completedWaves.Count > request.BattleCount) throw new InvalidDataException("More arena results than supplied parties.");
		var score = ArenaMatchScore.FromResults(request is GrandArenaRequest ? eBattleCategory.GRAND_ARENA : eBattleCategory.ARENA, completedWaves);
		if (score.Completed) return null;
		int index = score.NextWaveNumber - 1;
		if (index >= request.BattleCount) throw new InvalidDataException("GrandArena is undecided; supply the third party and its seed.");
		return Prepare(request, simulator, index);
	}

	/// <summary>Prepare a JJC or PJJC wave. Index is zero based in Battles, not in the received wave_info_list.</summary>
	public static PreparedArenaBattle Prepare(BattleRequest request, string resources, int index = 0) => Prepare(AsArena(request), new BattleSimulator(resources, request.MasterVersion), index);

	private static ArenaChallenge AsArena(BattleRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		return request.ToScenario() as ArenaChallenge ?? throw new InvalidDataException("Not an arena request.");
	}

	internal static PreparedArenaBattle Prepare(ArenaChallenge request, BattleSimulator simulator, int index = 0)
	{
		ArgumentNullException.ThrowIfNull(request);
		request.Validate();
		if ((uint)index >= (uint)request.BattleCount) throw new ArgumentOutOfRangeException(nameof(index));
		using var preparation = BattleSession.BeginPreparation();
		using var database = simulator.OpenDatabases();
		return Prepare(request, database, index);
	}

	/// <summary>Deconstruct the prepared wave into its individual products and controls.</summary>
	public static (PreparedBattleInputs Inputs, BattleExecutionInputs Execution) PrepareInputs(BattleRequest request, string resources, int index = 0)
	{
		var wave = Prepare(request, resources, index);
		return (wave.Inputs, wave.Execution);
	}

	private static PreparedArenaBattle Prepare(ArenaChallenge request, ResourceDatabases database, int index)
	{
		var master = new GrowthMasterData(database.Master);
		var duel = request.Battles[index];
		var battle = duel.Formation();
		bool grand = request is GrandArenaRequest;
		var growth = BattlePlanner.Growth(database.MasterVersion, request.Player, duel.Attackers.Characters.Select(c => c.ToRaw())) with
		{
			EnemyTeam = request.OpponentEnhancements ?? new RawTeamEnhance(null, Array.Empty<RawUnitRole>())
		};
		using var calculator = new GrowthCalculator(growth, database.Master, database.MasterVersion);
		var attackers = battle.Party.Where(id => id != 0).Select(calculator.PrepareArenaAttacker).ToArray();
		var defenders = duel.Defenders.Characters.Select(c => calculator.PrepareArenaDefender(c.ToRaw(), c.Bonus)).ToArray();
		var arena = new PreparedArenaRoster(grand ? eBattleCategory.GRAND_ARENA : eBattleCategory.ARENA, index + 1, request.OpponentTeamLevel, attackers, defenders);
		var products = new PreparedBattleProducts(database.MasterVersion, arena, new(calculator.CalculateTeam(), calculator.CalculateTeam(true)),
			calculator.PrepareAccountGrowth(), calculator.PrepareParameters(Array.Empty<int>()));
		database.RequireArenaResources(arena, products.Account);
		new SkillInputChecks(database.Master, database.Prefabs).RequireBattleSkills(products, (int)arena.Category);
		var definition = BattlePlanner.ArenaDefinition(request, database.MasterVersion, battle, arena, master);
		return new(new PreparedBattleInputs(definition, products) { ResourceRoot = database.Root }, battle.Execution());
	}

	internal static PreparedArenaUnit[] PrepareDefenders(GrowthCalculator calculator, WireUnit[] defense)
	{
		ArenaRequestValidation.CheckDeck(defense);
		return defense.Select(unit => calculator.PrepareArenaDefender(BattlePlanner.Unit(unit), BattlePlanner.Bonus(unit.BonusParam))).ToArray();
	}
}
