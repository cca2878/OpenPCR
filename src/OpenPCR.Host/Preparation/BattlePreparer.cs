using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Raw growth preparation, completed before Native Awake/Init. Every invocation returns fresh products.</summary>
public static class BattlePreparer
{
	/// <summary>Prepare the first battle to play, including an explicitly resumed EX party.</summary>
	public static PreparedBattle Prepare(BattleRequest request, string resources)
	{
		ArgumentNullException.ThrowIfNull(request);
		return new BattleSimulator(resources, request.MasterVersion).Prepare(request.ToScenario());
	}
	internal static PreparedBattle Prepare(BattleScenario request, BattleSimulator simulator)
	{
		ArgumentNullException.ThrowIfNull(request);
		return request switch
		{
			ArenaChallenge arena => ArenaBattlePreparer.Prepare(arena, simulator),
			LabyrinthRequest lab => LabyrinthBattlePreparer.Prepare(lab, simulator),
			ClanChallenge clan => Prepare(clan, simulator),
			_ => throw new NotSupportedException("Unknown battle scenario.")
		};
	}
	private static PreparedBattle Prepare(ClanChallenge request, BattleSimulator simulator)
	{
		request.Validate();
		using (BattleSession.BeginPreparation())
		{
			using var database = simulator.OpenDatabases();
			var plan = BattlePlanner.PlanClan(request, database.MasterVersion, new GrowthMasterData(database.Master));
			return new(Prepare(plan, database, request.Map), plan.Execution);
		}
	}
	internal static PreparedBattleInputs Prepare(PlannedBattle plan, ResourceDatabases resources, ClanBattleMap? clanMap = null)
	{
		var definition = plan.Definition;
		definition.Validate();
		using var calculator = new GrowthCalculator(plan.Growth, resources.Master, resources.MasterVersion);
		var owned = new List<OpenPCR.BattleInputs.PreparedUnit>(); OpenPCR.BattleInputs.PreparedUnit? support = null;
		var limited = new List<PreparedLimitedUnit>();
		void AddLimited(OpenPCR.BattleInputs.PreparedUnit product, bool isSupport)
		{
			limited.Add(new(product.Unique.Id, isSupport, product.Limited, product.LimitedInputs));
			if (calculator.CalculateConvertedLimited(isSupport ? product.Unique : product.Limited, isSupport) is { } converted)
				limited.Add(new(converted.Limited.Id, isSupport, converted.Limited, converted.Inputs));
		}
		foreach (int id in definition.Party)
		{
			if (id == 0) continue;
			if (id == 1) { support = calculator.CalculateSupport(definition.Support!.UnitId); AddLimited(support, true); }
			else { var product = calculator.CalculateUnit(id); owned.Add(product); AddLimited(product, false); }
		}
		var enemies = definition.Scene.EnemyIds.Select(calculator.CalculateEnemy).ToArray();
		var parameters = calculator.PrepareParameters(definition.Scene.EnemyIds);
		var account = calculator.PrepareAccountGrowth();
		var team = new OpenPCR.BattleInputs.PreparedTeamGrowth(calculator.CalculateTeam(), calculator.CalculateTeam(true));
		var products = new PreparedBattleProducts(definition.MasterVersion, owned, support, enemies, limited, team, account, parameters);
		resources.RequireUnitPrefabs(products);
		new SkillInputChecks(resources.Master, resources.Prefabs).RequireBattleSkills(products, definition.Scene.Category);
		return new(definition, products) { ResourceRoot = resources.Root, ClanMap = clanMap };
	}
}
