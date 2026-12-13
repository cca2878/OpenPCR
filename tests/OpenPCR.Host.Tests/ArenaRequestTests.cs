using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPCR.Runtime.Impl;
using Elements;
using OpenPCR.Host;

internal static class ArenaRequestTests
{
	internal static void Run(Action<bool, string> check)
	{
		var single = BattleRequest.Read("examples/battles/arena.json");
		var grand = BattleRequest.Read("examples/battles/grand-arena.json");
		check(single.Arena is not null && BattleRequest.Parse(grand.ToJson()).Battles[2].ArenaOpponent!.WaveNum == 3, "Arena requests lost mode/wave identity.");
		void Reject(Action action, string reason)
		{
			bool rejected = false;
			try { action(); }
			catch (Exception error) when (error is NotSupportedException or InvalidDataException or ArgumentException) { rejected = true; }
			check(rejected, reason);
		}
		foreach (var edit in new Action<JsonNode>[]
		{
			doc => doc["Arena"] = doc["GrandArena"]!.DeepClone(),
			doc => doc["Battles"]![0]!["Opening"]!["Auto"] = false,
			doc => doc["Battles"]![0]!["Opening"]!["SetUnits"] = new JsonArray(100101),
			doc => doc["Battles"]![1]!["Party"] = doc["Battles"]![0]!["Party"]!.DeepClone(),
			doc => doc["Battles"]![0]!["Opponent"] = null,
			doc => doc["Battles"]![1]!["Opponent"]!["wave_num"] = 1,
			doc => doc["Battles"]![0]!["Opponent"]!["seed"] = 1,
			doc => doc["Battles"]![1]!["Opponent"]!["vs_user_arena_deck"] = doc["Battles"]![0]!["Opponent"]!["vs_user_arena_deck"]!.DeepClone(),
			doc => doc["Battles"]![0]!["Opponent"]!["vs_user_arena_deck"]![0]!["ex_equip_slot"] = new JsonArray(new JsonObject { ["serial_id"] = 17 }, new JsonObject(), new JsonObject())
		})
		{
			var document = JsonNode.Parse(grand.ToJson())!;
			edit(document);
			Reject(() => BattleRequest.Parse(document.ToJsonString()), "Invalid arena request accepted: " + document);
		}
		var pending = ArenaMatchScore.FromResults(eBattleCategory.GRAND_ARENA, new[] { eBattleResult.TIME_OVER, eBattleResult.WIN });
		check(!pending.Completed && pending.NextWaveNumber == 3, "1:1 needs a third wave.");
		var decided = ArenaMatchScore.FromResults(eBattleCategory.GRAND_ARENA, new[] { eBattleResult.LOSE, eBattleResult.WIN, eBattleResult.WIN });
		check(decided.Completed && decided.AttackerWins == 2 && decided.DefenderWins == 1, "Incorrect third-wave score.");
		check(ArenaMatchScore.FromResults(eBattleCategory.ARENA, new[] { eBattleResult.TIME_OVER }).DefenderWins == 1, "Timeout must score for defense.");
		Reject(() => ArenaMatchScore.FromResults(eBattleCategory.GRAND_ARENA, new[] { eBattleResult.WIN, eBattleResult.WIN, eBattleResult.LOSE }), "Ran past decision.");
		Reject(() => ArenaMatchScore.FromResults(eBattleCategory.ARENA, new[] { eBattleResult.INVALID_VALUE }), "Incomplete wave counted as a loss.");
		var two = grand with { Battles = grand.Battles.Take(2).ToArray() };
		check(ArenaBattlePreparer.PrepareNext(two, "not-a-resource-directory", new[] { eBattleResult.TIME_OVER, eBattleResult.LOSE }) is null,
			"Decided PJJC requested a third party.");
		Reject(() => ArenaBattlePreparer.PrepareNext(two, "not-a-resource-directory", new[] { eBattleResult.WIN, eBattleResult.LOSE }), "Missing third party accepted at 1:1.");
	}

	internal static void CheckPreparation(string resources)
	{
		foreach (string name in new[] { "arena", "grand-arena" })
		{
			var request = BattleRequest.Read("examples/battles/" + name + ".json");
			CheckUnknownEquipment(request, resources);
			if (request.GrandArena is not null && ArenaBattlePreparer.PrepareNext(request, resources, new[] { eBattleResult.WIN, eBattleResult.TIME_OVER })?.WaveNumber != 3)
				throw new InvalidDataException("PJJC did not select the third wave from a tied score.");
			if (request.GrandArena is not null) CheckGrandArenaRandom(request, resources);
			for (int index = 0; index < request.Battles.Length; index++)
			{
				var wave = ArenaBattlePreparer.Prepare(request, resources, index);
				bool grand = request.GrandArena is not null;
				var attacker = wave.Attackers.Single(); var defender = wave.Defenders.Single();
				if (wave.WaveNumber != index + 1 || wave.Seed != request.Battles[index].Seed || wave.SystemId != (grand ? 402 : 401) ||
					wave.Category != (grand ? 7 : 3) || wave.Background != (grand ? 100002 : 100001) || wave.TimeLimitSeconds != 90 || wave.FrameRate != 30 ||
					wave.PartyType != (grand ? (ePartyType)(5 + index) : ePartyType.ARENA) || attacker.Unique.Id != defender.Unique.Id ||
					ReferenceEquals(attacker.Unique, defender.Unique) || ReferenceEquals(attacker.Inputs, defender.Inputs) || ReferenceEquals(wave.Team.Unit, wave.Team.Enemy) ||
					attacker.Unique.UnitLevel != 100 || defender.Unique.UnitLevel != 120 || defender.Unique.BonusParam.Hp != 123 || defender.Inputs.Attribute(1) <= 0)
					throw new InvalidDataException("Arena opening products mismatch: " + name + "/" + index);
				defender.Unique.SetUnitLevel(1);
				if (attacker.Unique.UnitLevel != 100 || ArenaBattlePreparer.Prepare(request, resources, index).Defenders.Single().Unique.UnitLevel != 120)
					throw new InvalidDataException("Arena products alias another side or request.");
			}
		}
		var document = JsonNode.Parse(BattleRequest.Read("examples/battles/arena.json").ToJson())!;
		var baseline = ArenaBattlePreparer.Prepare(BattleRequest.Parse(document.ToJsonString()), resources);
		var single = BattleRequest.Parse(document.ToJsonString());
		Dictionary<UnitRoleDefine.eRoleParamType, int> Role(int first)
		{
			var slot = new WireUnitRole(1, 1, first, 1, -1, 1, -1, 1, -1);
			var wave = ArenaBattlePreparer.Prepare(single with { Arena = single.Arena! with { Roles = new[] { slot } } }, resources);
			var roles = (Dictionary<int, Dictionary<UnitRoleDefine.eRoleParamType, int>>)OpenPCR.RuntimeBinding.Get(wave.Team.Enemy!, "roleBuffParameter")!;
			return roles[1];
		}
		if (Role(-1).Count != 0 || Role(0).GetValueOrDefault((UnitRoleDefine.eRoleParamType)2) != 300)
			throw new InvalidDataException("An uncreated role slot is not a created level-zero slot.");
		using (var sequence = BattleSequence.Start(BattleRequest.Parse(document.ToJsonString()), new BattleRunOptions(resources, 1)))
		{
			bool rejected = false;
			try { sequence.Current.BeginUbExploration(); }
			catch (NotSupportedException) { rejected = true; }
			if (!rejected) throw new InvalidDataException("Arena accepted manual UB exploration.");
			var partial = sequence.RunToEnd();
			if (partial.Completed || partial.Outcome is not null || partial.Battles.Single().Settlement is not null || !sequence.Current.Exhausted)
				throw new InvalidDataException("Arena incomplete frame budget invented a settlement.");
		}
		document["Player"]!["unit_list"]![0]!["ex_equip_slot"] = JsonNode.Parse("""[{"serial_id":91},{},{}]""");
		try
		{
			ArenaBattlePreparer.Prepare(BattleRequest.Parse(document.ToJsonString()), resources);
			throw new Exception("Accepted missing attacker EX inventory.");
		}
		catch (InvalidDataException error) when (error.Message.Contains("Missing EX inventory serial", StringComparison.Ordinal)) { }
		document["Player"]!["user_ex_equip"] = JsonNode.Parse("""[{"serial_id":91,"ex_equipment_id":4101301,"enhancement_pt":0}]""");
		var equipped = ArenaBattlePreparer.Prepare(BattleRequest.Parse(document.ToJsonString()), resources);
		if (equipped.Attackers[0].Inputs.Attribute(2) <= baseline.Attackers[0].Inputs.Attribute(2) ||
			equipped.Defenders[0].Inputs.Attribute(2) != baseline.Defenders[0].Inputs.Attribute(2))
			throw new InvalidDataException("Attacker EX equipment did not stay on its side.");
		var unit = document["Battles"]![0]!["Opponent"]!["arena_deck"]![0]!;
		unit["id"] = 105701; unit["unit_rarity"] = 6;
		unit["union_burst"]![0]!["skill_id"] = 1057001;
		unit["main_skill"]![0]!["skill_id"] = 1057002; unit["main_skill"]![1]!["skill_id"] = 1057003;
		unit["ex_skill"]![0]!["skill_id"] = 1057501;
		var converted = ArenaBattlePreparer.Prepare(BattleRequest.Parse(document.ToJsonString()), resources).Defenders[0];
		if (converted.Unique.Id != 105701 || converted.BattleUnitId != 170301 || converted.PrefabId != 170301 || converted.Unique.UnionBurst[0].SkillId != 1703011)
			throw new InvalidDataException("Arena rarity conversion lost the party identity, converted skill or prefab.");
		CheckHandoff(single, resources);
		Console.WriteLine("JJC and three independent PJJC waves: scene, mirror/conversion identities, growth, EX inventory and ownership passed.");
	}
	private static void CheckUnknownEquipment(BattleRequest request, string resources)
	{
		foreach (bool attacker in new[] { false, true })
		{
			var document = JsonNode.Parse(request.ToJson())!;
			var unit = attacker ? document["Player"]!["unit_list"]![0]! :
				document["Battles"]![0]!["Opponent"]![request.Arena is null ? "vs_user_arena_deck" : "arena_deck"]![0]!;
			var slots = new JsonArray(new JsonObject(), new JsonObject(), new JsonObject());
			int index = attacker ? 0 : 2;
			slots[index]!["ex_equipment_id"] = int.MaxValue;
			unit["ex_equip_slot"] = slots;
			string location = $"{(attacker ? "attacker" : "defender")} unit {unit["id"]} EX slot {index + 1}";
			try { ArenaBattlePreparer.PrepareInputs(BattleRequest.Parse(document.ToJsonString()), resources); }
			catch (InvalidDataException error) when (error.Message.Contains(location) && error.Message.Contains(int.MaxValue.ToString())) { continue; }
			throw new InvalidDataException("Accepted unknown direct EX equipment: " + location);
		}
	}

	private static void CheckGrandArenaRandom(BattleRequest request, string resources)
	{
		var previous = ScriptingRandom.Peek();
		try
		{
			string Run(int ambientSeed)
			{
				ScriptingRandom.SetSeed(ambientSeed);
				var ambient = ScriptingRandom.Peek();
				var result = BattleRunner.Run(request, new(resources, 50000));
				if (!result.Completed || result.Battles.Count < 2 || !ScriptingRandom.Peek().Equals(ambient) ||
					result.Battles.Any(entry => entry.Battle.ScriptExceptions is not null || !entry.Battle.RandomState.Equals(ambient)))
					throw new InvalidDataException("Grand Arena failed to restore the ambient RNG across waves.");
				var combat = result with { Battles = result.Battles.Select(entry => entry with { Battle = entry.Battle with { RandomState = default } }).ToArray() };
				return JsonSerializer.Serialize(combat, new JsonSerializerOptions { IncludeFields = true });
			}
			if (Run(71801) != Run(90137)) throw new InvalidDataException("Grand Arena combat or score depended on the ambient RNG.");
		}
		finally { ScriptingRandom.Current = previous; }
	}

	private static void CheckHandoff(BattleRequest request, string resources)
	{
		var options = new BattleRunOptions(resources, 50000);
		var json = new JsonSerializerOptions { IncludeFields = true };
		var previous = ScriptingRandom.Peek();
		try
		{
			ScriptingRandom.SetSeed(71801);
			var firstState = ScriptingRandom.Peek();
			var raw = BattleRunner.Run(request, options).Battles.Single();
			if (!raw.Battle.Completed || raw.Battle.ScriptExceptions is not null || !raw.Battle.RandomState.Equals(firstState) || !ScriptingRandom.Peek().Equals(firstState))
				throw new InvalidDataException("Raw arena run failed to settle and restore its ambient RNG.");
			ScriptingRandom.SetSeed(90137);
			var secondState = ScriptingRandom.Peek();
			var (prepared, _) = ArenaBattlePreparer.PrepareInputs(request, resources);
			var definition = prepared.Definition;
			var products = prepared.Products;
			var roster = products.Arena!;
			var alias = new PreparedArenaRoster(roster.Category, roster.WaveNumber, roster.DefenderTeamLevel, roster.Attackers, roster.Attackers);
			void Reject(Action invalid)
			{
				try { invalid(); }
				catch (InvalidDataException) { return; }
				throw new InvalidDataException("Accepted invalid prepared arena input.");
			}
			Reject(() => new PreparedBattleInputs(definition, new PreparedBattleProducts(products.MasterVersion, alias, products.Team, products.Account, products.Parameters)));
			Reject(() => new PreparedBattleInputs(definition with { Scene = definition.Scene with { TimeLimit = 91 } }, products));
			Reject(() => new PreparedBattleInputs(definition with { Scene = definition.Scene with { Category = 7 } }, products));
			Reject(() => new PreparedBattleInputs(definition with { Party = new[] { 999999, 0, 0, 0, 0 } }, products));
			Reject(() => BattleSession.Create(prepared, options, BattleExecutionInputs.Manual()).Dispose());
			if (products.Limited.Count != 0 || products.Owned.Count != 0 || products.Enemies.Count != 0) throw new InvalidDataException("Arena has PvE refresh products.");
			var defender = roster.Defenders.Single().Unique;
			var originalSlots = defender.ExEquipSlot;
			var invalidSlot = new ExtraEquipSlot();
			OpenPCR.RuntimeBinding.Set(invalidSlot, nameof(ExtraEquipSlot.ExEquipmentId), int.MaxValue);
			defender.SetExEquipSlot(new() { new(), invalidSlot, new() });
			Reject(() => BattleSession.Create(prepared, options).Dispose());
			defender.SetExEquipSlot(originalSlots);
			var rewrapped = new PreparedBattleInputs(definition, products);
			using (var session = BattleSession.Create(rewrapped, options))
			{
				bool exclusive = false;
				try { ArenaBattlePreparer.PrepareInputs(request, resources); }
				catch (InvalidOperationException) { exclusive = true; }
				if (!exclusive) throw new InvalidDataException("Prepared a new arena while the session owned the runtime.");
				session.RunToEnd();
				var result = session.ReadBattleResult();
				if (result.RandomState.Equals(firstState) || !result.RandomState.Equals(secondState) || !ScriptingRandom.Peek().Equals(secondState))
					throw new InvalidDataException("Settled arena RNG must match the pre-seed state before Dispose.");
				if (JsonSerializer.Serialize(result with { RandomState = firstState }, json) != JsonSerializer.Serialize(raw.Battle, json) ||
					JsonSerializer.Serialize(session.ReadArenaSettlement(), json) != JsonSerializer.Serialize(raw.Settlement, json))
					throw new InvalidDataException("Raw and injected arena runs differ in combat output under different ambient RNG states.");
			}
			if (!ScriptingRandom.Peek().Equals(secondState)) throw new InvalidDataException("Arena disposal changed the ambient RNG.");
			try { BattleSession.Create(prepared, options).Dispose(); }
			catch (InvalidOperationException error) when (error.Message.Contains("transferred")) { return; }
			throw new InvalidDataException("Reused a transferred arena product bundle.");
		}
		finally { ScriptingRandom.Current = previous; }
	}
}
