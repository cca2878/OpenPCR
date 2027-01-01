using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>Products and starting execution inputs for one Labyrinth battle (category 59, or one EX party).</summary>
/// <param name="State">For EX, the challenge state this party starts from; null for category 59.</param>
public sealed record PreparedLabyrinthBattle(PreparedBattleInputs Inputs, BattleExecutionInputs Execution, LabyrinthExState? State) : PreparedBattle(Inputs, Execution);

/// <summary>Raw account and received NPC sources become detached products before Native battle ownership.</summary>
public static class LabyrinthBattlePreparer
{
	/// <summary>Prepare category 59, or the first EX party to run (Labyrinth.start_state, or party 0 from the quest).</summary>
	public static PreparedLabyrinthBattle Prepare(BattleRequest request, string resources)
		=> Prepare(AsLabyrinth(request), new BattleSimulator(resources, request.MasterVersion));
	internal static PreparedLabyrinthBattle Prepare(LabyrinthRequest request, BattleSimulator simulator)
	{
		ArgumentNullException.ThrowIfNull(request);
		return Prepare(request, simulator, request.Labyrinth?.StartState);
	}
	internal static PreparedLabyrinthBattle Prepare(BattleRequest request, string resources, LabyrinthExState? state)
		=> Prepare(AsLabyrinth(request), new BattleSimulator(resources, request.MasterVersion), state);
	private static LabyrinthRequest AsLabyrinth(BattleRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		return request.ToScenario() as LabyrinthRequest ?? throw new InvalidDataException("Not a Labyrinth request.");
	}

	internal static PreparedLabyrinthBattle Prepare(LabyrinthRequest request, BattleSimulator simulator, LabyrinthExState? state)
	{
		request.Validate();
		using (BattleSession.BeginPreparation())
		{
			using var database = simulator.OpenDatabases();
			var masterRows = new GrowthMasterData(database.Master);
			var context = request.Labyrinth;
			var stage = LabyrinthStage.Read(masterRows, context.QuestId, context.Difficulty);
			bool isEx = stage.Category == 60;
			if (!isEx && request.Battles.Length != 1) throw new InvalidDataException("Quest " + context.QuestId + " is not an EX quest; describe exactly one battle.");
			int index = 0; PreparedLabyrinthExContext? ex = null;
			if (isEx)
			{
				state ??= LabyrinthExState.Initial(masterRows, context.QuestId);
				index = state.PartyIndex;
				if (index >= request.Battles.Length || request.Battles[index].Party.All(id => id == 0)) throw new InvalidDataException("EX party " + index + " is empty or not described.");
				var parties = Enumerable.Range(0, 3).Select(i => i < request.Battles.Length ? request.Battles[i].Formation().Party : new int[5]);
				ex = state.Prepare(parties);
				if (!ex.MatchesEnemyWave(stage.EnemyIds)) throw new InvalidDataException("EX state enemy records differ from the quest wave.");
			}
			else if (state is not null) throw new InvalidDataException("A start state applies only to EX quests.");
			var battle = request.Battles[index].Formation();
			var scene = new BattleScene(stage.Category, stage.EnemyIds.ToArray(), stage.TimeLimit, 0, battle.Seed, stage.Backgrounds.ToArray(), null, null);
			var definition = new BattleDefinition(database.MasterVersion, battle.Party.ToArray(), null, scene, BattlePlanner.Account(request.Player, masterRows),
				BattlePlanner.Settings(request.Settings, battle.Opening, bossInfinityHp: false, clanRehearsalMaxSpeed: null), BattlePlanner.Logging(request.Player));
			definition.Validate(preparedLabyrinth: true);
			var growth = BattlePlanner.Growth(database.MasterVersion, request.Player, context.AccountUnits.Select(c => c.ToRaw()));
			using var calculator = new GrowthCalculator(growth, database.Master, database.MasterVersion);
			var account = growth.Units.Keys.ToDictionary(id => id, id => calculator.CalculateUnit(id));
			var units = context.Roster.ToDictionary(source => source.Character.Id,
				source => source.Source == LabyrinthUnitSource.Player ? account[source.Character.Id] : calculator.CalculateLabyrinthNpc(source.Character.ToRaw(), source.Character.Bonus, source.ConnectRankLimit));
			var owned = battle.Party.Where(id => id > 1).Select(id => units[id]).ToArray();
			var npcs = context.Roster.Where(source => source.Source == LabyrinthUnitSource.Npc).Select(source => source.Character.Id).ToHashSet();
			var limited = new List<PreparedLimitedUnit>();
			foreach (var unit in owned)
			{
				limited.Add(new(unit.Unique.Id, false, unit.Limited, unit.LimitedInputs));
				var converted = npcs.Contains(unit.Unique.Id) ? calculator.CalculateConvertedLabyrinthNpc(unit.Unique) : calculator.CalculateConvertedLimited(unit.Unique, false);
				if (converted is { } product) limited.Add(new(product.Limited.Id, false, product.Limited, product.Inputs));
			}
			var mode = calculator.PrepareLabyrinthMode(new LabyrinthGrowthContext(context.Difficulty, context.AlphaRupee,
				context.Roster.Select(m => new LabyrinthOwnedUnit(m.Character.Id, (int)m.Source)),
				context.Relics.Select(relic => new LabyrinthOwnedRelic(relic.RelicId, relic.EffectedCount, relic.Enable)), context.EnhanceNodes));
			var products = new PreparedBattleProducts(database.MasterVersion, owned, null, stage.EnemyIds.Select(calculator.CalculateLabyrinthEnemy), limited,
				new(calculator.CalculateTeam(), calculator.CalculateTeam(true)), calculator.PrepareAccountGrowth(),
				calculator.PrepareLabyrinthParameters(stage.Category, context.QuestId, context.Difficulty));
			database.RequireUnitPrefabs(products);
			var skills = new SkillInputChecks(database.Master, database.Prefabs);
			skills.RequireBattleSkills(products, stage.Category, context.QuestId, mode.Runtime);
			RequireRelicSkills(skills, masterRows, mode.Runtime);
			var labyrinth = new PreparedLabyrinthContext(context.QuestId, 0, 0, mode.Runtime, units.Values, mode.Reinforcement, mode.RelicPassive, ex, account.Values);
			return new(new PreparedBattleInputs(definition, products, labyrinth) { ResourceRoot = database.Root }, battle.Execution(), isEx ? state : null);
		}
	}

	// Only effects selected for this battle are instantiated. Relic actions bypass the player replacement table.
	private static void RequireRelicSkills(SkillInputChecks skills, GrowthMasterData master, PreparedLabyrinthInputs mode)
	{
		foreach (int groupId in mode.ActiveEffectGroups.Concat(mode.MarkEffectGroups))
		{
			var group = master.Require("labyrinth_relic_effect_group", "effect_group_id", groupId);
			for (int i = 1; i <= 5; i++)
			{
				int id = group.Int("effect_id_" + i);
				if (id == 0) continue;
				var effect = master.Require("labyrinth_relic_effect", "effect_id", id);
				if (effect.Int("effect_type") != (int)LabyrinthDefine.eRelicEffectType.BATTLE_SKILL) continue;
				int skillId = effect.Int("effect_value_1");
				skills.RequireSkill(skillId, replace: false);
				foreach (var timing in master.GroupBy("relic_skill_exec_time", "skill_id", skillId))
				{
					int count = timing.Int("repeat_count");
					if (count != 0)
						throw new OutOfBoundaryException($"Repeated relic skill timing is unsupported: skill_id={skillId}, repeat_count={count}.");
				}
			}
		}
	}
}
