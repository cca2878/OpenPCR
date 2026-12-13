using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using Elements.Data;
using OpenPCR.Host;

internal static class LibraryApiTests
{
	internal static void Run(string resources)
	{
		var options = new BattleRunOptions(resources, 50000);
		BattleRequest Read(string name) => BattleRequest.Read("tests/data/v2/" + name + ".json");
		var example = Read("arena");
		MasterSessionIsolationTests.Run(resources, example.MasterVersion);
		var simulator = new BattleSimulator(resources, example.MasterVersion);
		var duel = example.Battles[0];
		var imported = (ArenaRequest)simulator.Import(example);
		// The v2 example gives a rank-1 character every skill; levels written per slot keep slots the rank has not opened.
		BattleCharacter unit;
		using (var growth = simulator.OpenGrowth(imported.Player.Releases))
			unit = growth.Character(new CharacterDeclaration(100101, 100, 3, 1) { SkillLevels = new(100, [100, 100], [100]) });
		var defender = unit with { Level = 120, Bonus = imported.Battles[0].Defenders.Slots[0]!.Bonus };
		var arena = new ArenaRequest(imported.Player, example.Settings, example.Arena!.OpponentTeamLevel,
			[new ArenaDuel(new BattleParty(unit), new BattleParty(defender), duel.Seed, duel.Opening.Speed)])
		{ OpponentEnhancements = imported.OpponentEnhancements };
		CheckStandardSkills(simulator, arena, unit);
		var single = simulator.Run(arena);
		int ownedPower = simulator.CalculateCharacterPower(arena.Player, unit);
		Check(simulator.CalculateCharacterPower(arena.Player with { ReadStoryIds = [1001002] }, unit) == ownedPower + 15,
			"Owned character power lost the story bonus from its player.");
		Check(simulator.CalculateCharacterPower(arena.Player with { TeamLevel = 1 }, unit with { Bonus = defender.Bonus }) == ownedPower,
			"Owned power used a Limited level or a received character's bonus.");
		var wire = BattleRunner.Run(example, options).Battles.Single();
		Check(single.Settlement is { } settle && settle.Hp.SequenceEqual(((ArenaWaveSettlement)wire.Settlement!).Hp) &&
			single.Battle.Csv == wire.Battle.Csv && single.Battle.ScriptExceptions is null, "Typed and v2 arena runs differ.");
		Check(simulator.Run(arena, maxEngineFrames: 1).Settlement is null, "Frame budget produced a settlement.");

		var changed = simulator.Run(arena with { Battles = [arena.Battles[0] with { Attackers = new BattleParty(unit with { Level = 50 }) }], Settings = arena.Settings with { FrameRate = 30 } });
		Check(changed.Battle.Units.First(u => !u.Enemy).MaxHp < single.Battle.Units.First(u => !u.Enemy).MaxHp, "The simulator reused the previous player's stats.");
		var arenaWave = simulator.Prepare(arena);
		var otherVersion = new BattleSimulator(resources, "200001010000");
		RejectDeployment(() => otherVersion.Import(example));
		RejectDeployment(() => otherVersion.CreateSession(arenaWave).Dispose());
		RejectDeployment(() => new BattleSimulator(Path.Combine(resources, "another-root"), simulator.MasterVersion).CreateSession(arenaWave).Dispose());
		Check(simulator.Run(arenaWave).Battle.Csv == single.Battle.Csv, "An incompatible deployment consumed the prepared wave.");

		var grand = (GrandArenaRequest)simulator.Import(Read("grand-arena"));
		var reference = simulator.Run(grand);
		using (var sequence = simulator.Start(grand))
		{
			grand.Battles[1] = grand.Battles[1] with { Attackers = new BattleParty() };
			grand.Player.LogSwitches.Clear();
			sequence.Current.RunToEnd();
			Check(sequence.Status == BattleSequenceStatus.ReadyToAdvance, "Cannot advance after first wave.");
			sequence.Advance();
			var history = sequence.ReadResult().Battles[0];
			history.Battle.Units[0] = history.Battle.Units[0] with { Hp = -17 };
			((ArenaWaveSettlement)history.Settlement!).Hp[0] = new("attacker", -17, -17);
			var result = sequence.RunToEnd();
			Check(result.Status == BattleSequenceStatus.Completed && result.Battles.Count == reference.Battles.Count &&
				result.Battles.Zip(reference.Battles).All(pair => pair.First.Battle.Csv == pair.Second.Battle.Csv &&
					pair.First.Battle.Units.SequenceEqual(pair.Second.Battle.Units) &&
					((ArenaWaveSettlement)pair.First.Settlement!).Hp.SequenceEqual(pair.Second.Settlement!.Hp)), "Caller mutation changed a wave or its history.");
		}
		grand = (GrandArenaRequest)simulator.Import(Read("grand-arena"));
		var second = grand.Battles[1];
		var tied = grand with { Battles = [grand.Battles[0], second with { Defenders = new BattleParty(second.Defenders.Slots[0]! with { Level = 1, Rarity = 1, Bonus = null }) }] };
		var undecided = simulator.Run(tied);
		Check(undecided.Status == BattleSequenceStatus.MissingParty && undecided.Score.AttackerWins == 1 &&
			undecided.Score.DefenderWins == 1 && !undecided.Score.Completed, "Undecided two-party match lost its score.");

		var bad = second.Defenders.Slots[0]! with { ExEquipment = [new(0, int.MaxValue, 0, null), new(0, 0, 0, null), new(0, 0, 0, null)] };
		grand.Battles[1] = second with { Defenders = new BattleParty(bad) };
		using (var sequence = simulator.Start(grand))
		{
			sequence.Current.RunToEnd();
			try { sequence.Advance(); throw new Exception("Invalid second wave started."); }
			catch (InvalidDataException error) when (error.Message.Contains("EX slot")) { }
			var partial = sequence.ReadResult();
			Check(sequence.TransitionError is InvalidDataException && sequence.Index == 1 && partial.Status == BattleSequenceStatus.Faulted &&
				!partial.Completed && partial.Battles.Count == 1 && partial.Battles[0].Settlement is ArenaWaveSettlement, "Failed transition lost the first settlement.");
		}

		var lab = (LabyrinthRequest)simulator.Import(Read("labyrinth-normal"));
		var prepared = simulator.Prepare(lab);
		var operation = new PlayerOperation(PlayerOperationAnchor.BattleFrame, 200, "auto_mode", Value: true);
		RejectControls(() => BattleSession.Create(prepared.Inputs, options, prepared.Execution with { Operations = [operation] }).Dispose());
		using (var session = simulator.CreateSession(prepared))
		{
			Check(!session.SupportsPlayerOperations, "Labyrinth advertised live controls.");
			RejectControls(() => session.ReplaceFutureOperations([operation]));
			RejectControls(session.BeginUbExploration);
			Check(!session.IsFaulted && session.ReadPlayerInputs().Operations.Length == 0, "Rejected controls modified a session.");
		}
		var ex = (LabyrinthRequest)simulator.Import(Read("labyrinth-ex"));
		var challenge = simulator.Run(ex);
		var next = challenge.Battles.First().Next ?? throw new Exception("Expected EX continuation.");
		var resumed = simulator.Run(ex with { Labyrinth = ex.Labyrinth with { StartState = next } });
		Check(challenge.Outcome is not null && resumed.Outcome is not null &&
			resumed.Battles.First().Index == next.PartyIndex && resumed.Battles.Last().Battle.Csv == challenge.Battles.Last().Battle.Csv,
			"EX resume did not reproduce the final party.");
		var clan = (ClanTrialRequest)simulator.Import(Read("trial"));
		var support = new OpenPCR.Growth.RawSupportUnit(100201, 100, 3, 0, 7, 0, 0, null, [100], [90, 80], [70], [], [], [], [], null, null);
		var supported = clan with { Battle = clan.Battle with { Party = new BattleParty(unit).WithSupport(4, support) } };
		var supportInput = simulator.Prepare(supported).Inputs;
		Check(supportInput.Definition.Party.SequenceEqual(new[] { unit.Id, 0, 0, 0, 1 }) && supportInput.Products.Support?.Unique.Id == support.Id,
			"The training support was not bound to the specified party slot.");
		using (var session = simulator.CreateSession(simulator.Prepare(clan)))
		{
			try { simulator.CalculateCharacterPower(arena.Player, unit); throw new Exception("Power preparation overlapped a live session."); }
			catch (InvalidOperationException error) when (error.Message.Contains("unowned runtime session")) { }
			Check(session.SupportsPlayerOperations, "Trial lost live player controls.");
			using var checkpoint = session.Capture();
			session.Step(90);
			var first = session.ReadBattleResult();
			session.Restore(checkpoint);
			session.Step(90);
			var again = session.ReadBattleResult();
			Check(first.BattleFrame == again.BattleFrame && first.Csv == again.Csv && first.RandomState.Equals(again.RandomState), "Checkpoint replay changed.");
		}
		var trial = simulator.Run(clan);
		Check(trial.Settlement is { TotalDamage: >= 0 }, "Typed trial settlement is missing.");
		CheckClanMap(simulator, clan, trial);
		Console.WriteLine("Library API: typed runs, ownership, failed transition, controls, EX resume and checkpoint replay passed.");
		GrowthDeclarationTests.Run(resources);
	}

	private static void CheckClanMap(BattleSimulator simulator, ClanTrialRequest trial, BattleReport<ClanBattleSettlement> expected)
	{
		int period = trial.ClanBattleId;
		var rows = new List<ClanBattleMapRow>();
		using (var resources = simulator.OpenDatabases())
		using (var command = resources.Master.CreateCommand())
		{
			command.CommandText = "SELECT * FROM clan_battle_2_map_data WHERE clan_battle_id = $period ORDER BY id DESC";
			command.Parameters.AddWithValue("$period", period);
			using var reader = command.ExecuteReader();
			int Next(string column) => reader.GetInt32(reader.GetOrdinal(column));
			while (reader.Read())
			{
				var bosses = Enumerable.Range(1, 5).Select(slot => new ClanBattleBossSlot(Next("boss_id_" + slot), Next("wave_group_id_" + slot)));
				rows.Add(new(1_000_000 + Next("id"), Next("phase"), Next("lap_num_from"), Next("lap_num_to"), Next("aura_effect"), bosses));
			}
		}
		var map = new ClanBattleMap(period, rows);
		rows.Clear();
		var preferredIds = map.Rows.Select(row => row.Id).Order().ToArray();
		using (var sequence = simulator.Start(trial with { Map = map }))
		{
			var master = ManagerSingleton<MasterDataManager>.Instance.masterClanBattle2MapData;
			var group = master.GetListWithClanBattleId(period);
			Check(master.dictionary.Where(row => row.Value.clan_battle_id == period).Select(row => row.Key).SequenceEqual(preferredIds) &&
				group.SequenceEqual(preferredIds.Select(id => master.Get(id))), "Explicit maps lost map ID order or the runtime period index.");
			var actual = sequence.RunToEnd().Battles.Single();
			Check(actual.Battle.Csv == expected.Battle.Csv && actual.Battle.RandomState.Equals(expected.Battle.RandomState) &&
				((ClanBattleSettlement?)actual.Settlement)?.TotalDamage == expected.Settlement?.TotalDamage, "Explicit maps changed the equivalent trial.");
		}
		using (simulator.CreateSession(simulator.Prepare(trial)))
		{
			var master = ManagerSingleton<MasterDataManager>.Instance.masterClanBattle2MapData;
			Check(!preferredIds.Any(master.dictionary.ContainsKey) && master.GetListWithClanBattleId(period).Count == preferredIds.Length,
				"Explicit maps leaked into a later deployment-backed session.");
		}
	}

	/// <summary>SkillLevels derive skill identities from the masterdata; the prepared character carries them.</summary>
	private static void CheckStandardSkills(BattleSimulator simulator, ArenaRequest arena, BattleCharacter hiyori)
	{
		Elements.UnitData Prepare(BattleCharacter character) =>
			simulator.Prepare(arena with { Battles = [arena.Battles[0] with { Attackers = new BattleParty(null, character) }] }, index: 0).Attackers.Single().Unique;
		using var growth = simulator.OpenGrowth(arena.Player.Releases);
		CharacterDeclaration Levels(CharacterDeclaration character, SkillLevels levels) => character with { Skills = null, SkillLevels = levels };

		MaxOr<int>[] main = [62, 0];
		var perSlot = growth.Character(Levels(hiyori, new(81, main, [33])));
		main[0] = 9;
		var prepared = Prepare(perSlot);
		Check(prepared.UnionBurst[0].SkillId == 1001001 && prepared.UnionBurst[0].SkillLevel == 81 &&
			prepared.MainSkill[0].SkillId == 1001002 && prepared.MainSkill[0].SkillLevel == 62 &&
			prepared.MainSkill[1].SkillId == 1001003 && prepared.MainSkill[1].SkillLevel == 0 &&
			prepared.ExSkill[0].SkillId == 1001501 && prepared.ExSkill[0].SkillLevel == 33, "Wrong standard slot identity or level.");

		var saren = new CharacterDeclaration(110301, 300, 5, 30) { SkillLevels = new(299, [260, 87], [98]), UniqueEquipment = [new(131031, true, 1)] };
		Check(Prepare(growth.Character(saren)).MainSkill[0].SkillId == 1103012, "Missing equipped skill evolution below its RF threshold.");
		var rf = Prepare(growth.Character(saren with { SkillLevels = new(299, [261, 87], [98]) }));
		Check(rf.MainSkill[0].SkillId == 1103212 && rf.MainSkill[0].SkillLevel == 261 && rf.MainSkill[1].SkillLevel == 87,
			"Equipped RF skill did not follow its own invested level.");
		var converted = Prepare(growth.Character(new CharacterDeclaration(105701, 100, 6, 7) { SkillLevels = new(85, [55, 23], [90]) }));
		Check(converted.Id == 105701 && converted.UnionBurst[0].SkillId == 1703011 && converted.UnionBurst[0].SkillLevel == 85 &&
			converted.MainSkill[0].SkillId == 1703012 && converted.MainSkill[1].SkillId == 1703003 && converted.MainSkill[1].SkillLevel == 23,
			"Rarity conversion lost identity or invested levels.");
		var exact = Prepare(hiyori with { Skills = new CharacterSkills([new(1001001, 73)], [new(1001003, 19, 1)], []) { Free = [new(1001501, 45, 2)] } });
		Check(exact.MainSkill.Count == 1 && exact.MainSkill[0].SkillId == 1001003 && exact.MainSkill[0].SkillLevel == 19 && exact.MainSkill[0].SlotNumber == 1 &&
			exact.FreeSkill.Single().SkillId == 1001501 && exact.FreeSkill[0].SkillLevel == 45 && exact.FreeSkill[0].SlotNumber == 2,
			"Explicit selected skills lost their identity, level or slot.");
		try { growth.Character(Levels(hiyori, new(100, [75], [50]))); }
		catch (InvalidDataException error) when (error.Message.Contains("main_skill slot 2")) { return; }
		throw new Exception("Accepted a missing level for a defined skill slot.");
	}

	private static void RejectDeployment(Action action)
	{
		try { action(); }
		catch (InvalidDataException) { return; }
		throw new Exception("Accepted an incompatible resource deployment.");
	}
	private static void RejectControls(Action action)
	{
		try { action(); }
		catch (NotSupportedException) { return; }
		throw new Exception("Labyrinth accepted in-battle player controls.");
	}
	private static void Check(bool condition, string message)
	{
		if (!condition) throw new Exception(message);
	}
}
