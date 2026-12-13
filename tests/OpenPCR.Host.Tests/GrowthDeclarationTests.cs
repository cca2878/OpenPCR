using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using OpenPCR.Host;

/// <summary>Declarations against a deployed masterdata, checked with independent queries; products stay explicit.</summary>
internal static class GrowthDeclarationTests
{
	internal static void Run(string resources)
	{
		string trialPath = Path.Combine("examples", "battles", "trial-five.json");
		var document = BattleDocument.Read(trialPath, resources);
		var simulator = new BattleSimulator(resources, document.MasterVersion);
		var options = BattleDocument.SerializerOptions;
		using var master = new SqliteConnection($"Data Source={ResourceDatabases.MasterPath(resources, document.MasterVersion)};Mode=ReadOnly");
		master.Open();
		long Scalar(string sql) { using var command = master.CreateCommand(); command.CommandText = sql; return Convert.ToInt64(command.ExecuteScalar()); }
		List<long[]> Query(string sql)
		{
			using var command = master.CreateCommand(); command.CommandText = sql;
			using var reader = command.ExecuteReader();
			var rows = new List<long[]>();
			while (reader.Read()) rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToInt64(reader.GetValue(i))).ToArray());
			return rows;
		}
		int teamMax = (int)Scalar("SELECT COUNT(*) FROM experience_team") - 1;
		int Increase(int id)
		{
			int stage = (int)Scalar($"SELECT COALESCE(MAX(exceed_stage), 0) FROM exceed_level_unit WHERE unit_id={id}");
			return stage == 0 ? 0 : (int)Scalar($"SELECT increase_level_limit FROM exceed_level_stage WHERE exceed_stage={stage}");
		}

		// A v3 document may write declarations; reading it against the resources yields explicit products.
		int[] ids = [100101, 100201, 100301, 101101, 105901];
		var json = JsonNode.Parse(File.ReadAllText(trialPath))!;
		var scene = json["Scenario"]!;
		scene["Player"]!["TeamLevel"] = "Max";
		scene["Player"]!["ReadStoryIds"] = "Max";
		scene["Player"]!["Releases"]!["KnightEnhance"] = true;
		scene["Battle"]!["Party"]!["Slots"] = new JsonArray(ids.Select(id => JsonSerializer.SerializeToNode(CharacterDeclaration.Max(id), options)).ToArray());
		scene["Battle"]!["Opening"]!["SetUnits"] = new JsonArray();
		Check(scene["Battle"]!["Party"]!["Slots"]![0]!["Level"]!.GetValue<string>() == "Max", "A declaration is not written with Max.");
		Reject(() => BattleDocument.ParseExplicit(json.ToJsonString()), "The explicit reader accepted declarations.");
		var misspelled = json.DeepClone();
		misspelled["Scenario"]!["Battle"]!["Party"]!["Slots"]![0]!["Level"] = "Maximum";
		Reject(() => BattleDocument.Parse(misspelled.ToJsonString(), resources), "A misspelled Max was accepted.");
		var declared = BattleDocument.Parse(json.ToJsonString(), resources);
		var resolved = (ClanTrialRequest)declared.Scenario;
		Check(BattleDocument.ParseExplicit(declared.ToJson()).ToJson() == declared.ToJson(), "The expanded document is not explicit.");
		Check(resolved.Player.TeamLevel == teamMax, "Team level Max is not the experience_team row count minus one.");
		var charas = ids.Select(id => id / 100).ToHashSet();
		var expectedStories = new SortedSet<int>();
		using (var command = master.CreateCommand())
		{
			command.CommandText = "SELECT * FROM chara_story_status";
			using var reader = command.ExecuteReader();
			while (reader.Read())
				if (Enumerable.Range(1, 20).Any(i => charas.Contains(reader.GetInt32(reader.GetOrdinal("chara_id_" + i))))) expectedStories.Add(reader.GetInt32(reader.GetOrdinal("story_id")));
		}
		Check(expectedStories.Count > 0 && resolved.Player.ReadStoryIds.SequenceEqual(expectedStories), "Max stories are not the stories reaching the party.");

		foreach (var character in resolved.Battle.Party.Characters)
		{
			int id = character.Id;
			string who = " for " + id;
			int stage = (int)Scalar($"SELECT COALESCE(MAX(exceed_stage), 0) FROM exceed_level_unit WHERE unit_id={id}");
			Check(character.ExceedStage == stage && character.Level == teamMax + Increase(id), "Level cap is not the team level plus the stage increase" + who);
			Check(character.Rarity == Scalar($"SELECT MAX(rarity) FROM unit_rarity WHERE unit_id={id}"), "Rarity Max" + who);
			int rank = (int)Scalar($"SELECT MAX(promotion_level) FROM unit_promotion WHERE unit_id={id}");
			Check(character.Rank == rank, "Rank Max" + who);
			var equipment = Query($"SELECT equip_slot_1, equip_slot_2, equip_slot_3, equip_slot_4, equip_slot_5, equip_slot_6 FROM unit_promotion WHERE unit_id={id} AND promotion_level={rank}")[0];
			Check(character.Equipment.Select(s => (long)s.Id).SequenceEqual(equipment), "Equipment is not the rank's slots" + who);
			foreach (var slot in character.Equipment)
			{
				if (slot.Id == 999999) { Check(!slot.IsSlot && slot.EnhancementLevel == 0, "An unreleased slot is equipped" + who); continue; }
				var top = Query($"SELECT equipment_enhance_level, total_point FROM equipment_enhance_data WHERE promotion_level=(SELECT promotion_level FROM equipment_data WHERE equipment_id={slot.Id}) ORDER BY equipment_enhance_level DESC LIMIT 1")[0];
				Check(slot.IsSlot && slot.EnhancementLevel == top[0] && slot.EnhancementPt == top[1], "Equipment is not fully enhanced" + who);
			}
			var unique = Query($"SELECT equip_id, equip_slot FROM unit_unique_equipment WHERE unit_id={id} ORDER BY equip_slot");
			Check(character.UniqueEquipment.Length == unique.Count, "Unique equipment slots" + who);
			for (int i = 0; i < unique.Count; i++)
			{
				var slot = character.UniqueEquipment[i];
				long equipSlot = unique[i][1];
				long uniqueRank = equipSlot == 1
					? Scalar($"SELECT MAX(unique_equip_rank) + 1 FROM unique_equipment_rankup WHERE equip_id={unique[i][0]} AND unit_level<={character.Level}")
					: Scalar("SELECT rank FROM unique_equipment_enhance_data WHERE equip_slot=2 ORDER BY enhance_level DESC LIMIT 1");
				var top = Query($"SELECT enhance_level, total_point FROM unique_equipment_enhance_data WHERE equip_slot={equipSlot} AND rank={uniqueRank} ORDER BY enhance_level DESC LIMIT 1")[0];
				Check(slot.Id == unique[i][0] && slot.IsSlot && slot.EnhancementLevel == top[0] && slot.EnhancementPt == top[1] && slot.Rank == uniqueRank,
					$"Unique equipment slot {equipSlot} is not at its highest level" + who);
			}
			var categories = Query($"SELECT slot_category_1, slot_category_2, slot_category_3 FROM unit_ex_equipment_slot WHERE unit_id={id}")[0];
			long points = Scalar("SELECT MAX(total_point) FROM ex_equipment_enhance_data WHERE rarity=3");
			foreach (var slots in new[] { character.ExEquipment, character.ClanExEquipment })
			{
				var items = slots.Select(s => Query($"SELECT category, rarity, clan_battle_equip_flag FROM ex_equipment_data WHERE ex_equipment_id={s.ExEquipmentId}")[0]).ToArray();
				Check(items.Select(r => r[0]).SequenceEqual(categories) && items.All(r => r[1] == 3 && r[2] == 1) &&
					slots.All(s => s.SerialId == 0 && s.EnhancementPt == points && s.SubStatus is { Count: 0 }), "EX slots are not the full guild gold items" + who);
			}
			var skills = character.Skills;
			Check(skills.UnionBurst.Concat(skills.Main).Concat(skills.Ex).All(s => s.SkillLevel == character.Level), "Skill levels are not the character level" + who);
			long exBase = Scalar($"SELECT ex_skill_1 FROM unit_skill_data WHERE unit_id={id}"), exEvolved = Scalar($"SELECT ex_skill_evolution_1 FROM unit_skill_data WHERE unit_id={id}");
			Check(skills.Ex[0].SkillId == (exEvolved > 0 ? exEvolved : exBase), "EX skill is not evolved at rarity 5 or more" + who);
		}
		Check(simulator.Check(resolved).Count == 0, "Expanded Max growth produced findings.");
		Check(simulator.Run(resolved).Settlement is { TotalDamage: > 0 }, "The expanded training-ground battle did not run.");

		// C# declarations expand through GrowthResolver; explicit members stay as written.
		var releases = resolved.Player.Releases;
		using var growth = simulator.OpenGrowth(releases);
		const int unit = 101101;
		var category = Query($"SELECT slot_category_1, slot_category_2 FROM unit_ex_equipment_slot WHERE unit_id={unit}")[0];
		long pink = Scalar($"SELECT MIN(ex_equipment_id) FROM ex_equipment_data WHERE category={category[0]} AND rarity=4 AND clan_battle_equip_flag=0");
		var pieces = growth.Character(new CharacterDeclaration(unit, 300, 5, 30)
		{
			SkillLevels = new(MaxOr.Max, [MaxOr.Max, 200], [MaxOr.Max]),
			Equipment = [new(MaxOr.Max, true, MaxOr.Max), new(MaxOr.Max, false, MaxOr.Max), new(MaxOr.Max, true, 2, 77)],
			UniqueEquipment = [new(MaxOr.Max, true, MaxOr.Max) { Rank = 25 }, new(MaxOr.Max, true, MaxOr.Max) { Rank = MaxOr.Max }],
			ExEquipment = [new(0, (int)pink, MaxOr.Max, []), new(0, MaxOr.Max, MaxOr.Max, []), new(0, 0, 0, [])]
		}, teamLevel: 300);
		Check(pieces.Skills.UnionBurst[0].SkillLevel == 300 && pieces.Skills.Main.Select(m => m.SkillLevel).SequenceEqual([300, 200]) && pieces.Skills.Ex[0].SkillLevel == 300,
			"Per-slot Max skill levels are not the character level beside explicit ones.");
		var rank30 = Query($"SELECT equip_slot_1, equip_slot_2, equip_slot_3 FROM unit_promotion WHERE unit_id={unit} AND promotion_level=30")[0];
		var top0 = Query($"SELECT equipment_enhance_level, total_point FROM equipment_enhance_data WHERE promotion_level=(SELECT promotion_level FROM equipment_data WHERE equipment_id={rank30[0]}) ORDER BY 1 DESC LIMIT 1")[0];
		Check(pieces.Equipment[0] == new OpenPCR.Growth.RawEquipSlot((int)rank30[0], true, (int)top0[0], (int)top0[1]) && pieces.Equipment[1] == new OpenPCR.Growth.RawEquipSlot((int)rank30[1], false, 0, 0)
			&& pieces.Equipment[2] == new OpenPCR.Growth.RawEquipSlot((int)rank30[2], true, 2, 77), "Per-slot equipment declarations expanded wrongly.");
		var rank25 = Query("SELECT enhance_level, total_point FROM unique_equipment_enhance_data WHERE equip_slot=1 AND rank=25 ORDER BY 1 DESC LIMIT 1")[0];
		var second = Query("SELECT enhance_level, total_point, rank FROM unique_equipment_enhance_data WHERE equip_slot=2 ORDER BY 1 DESC LIMIT 1")[0];
		Check(pieces.UniqueEquipment[0].EnhancementLevel == rank25[0] && pieces.UniqueEquipment[0].EnhancementPt == rank25[1] && pieces.UniqueEquipment[0].Rank == 25,
			"Unique equipment with an explicit rank is not at the rank's highest level.");
		Check(pieces.UniqueEquipment[1].EnhancementLevel == second[0] && pieces.UniqueEquipment[1].EnhancementPt == second[1] && pieces.UniqueEquipment[1].Rank == second[2],
			"Unique equipment slot 2 Max is not its highest level.");
		long guild2 = Scalar($"SELECT ex_equipment_id FROM ex_equipment_data WHERE category={category[1]} AND rarity=3 AND clan_battle_equip_flag=1");
		long pinkPoints = Scalar("SELECT MAX(total_point) FROM ex_equipment_enhance_data WHERE rarity=4"), goldPoints = Scalar("SELECT MAX(total_point) FROM ex_equipment_enhance_data WHERE rarity=3");
		Check(pieces.ExEquipment[0].ExEquipmentId == pink && pieces.ExEquipment[0].EnhancementPt == pinkPoints &&
			pieces.ExEquipment[1].ExEquipmentId == guild2 && pieces.ExEquipment[1].EnhancementPt == goldPoints && pieces.ExEquipment[2].ExEquipmentId == 0,
			"Per-slot EX declarations expanded wrongly.");
		var byLevel = growth.Character(new CharacterDeclaration(unit, 300, 5, 30) { SkillLevels = new(300), UniqueEquipment = [new(MaxOr.Max, true, 300) { Rank = MaxOr.Max }] }).UniqueEquipment[0];
		var row300 = Query("SELECT rank, total_point FROM unique_equipment_enhance_data WHERE equip_slot=1 AND enhance_level=300")[0];
		Check(byLevel.Rank == row300[0] && byLevel.EnhancementPt == row300[1], "A Max rank beside an explicit level is not the level's row.");
		Check(growth.Character(CharacterDeclaration.Max(unit) with { Level = 250 }) is { Level: 250 } explicitLevel && explicitLevel.Skills.UnionBurst[0].SkillLevel == 250,
			"An explicit level did not bound the Max skill levels.");

		// Rank opens skill slots (unlock_skill_data) and unique equipment (rank 7); levels written per slot are kept.
		foreach (var (rank, main, ex) in new[] { (1, 0, 0), (3, 1, 0), (6, 2, 0), (7, 2, 1) })
		{
			var gated = growth.Character(CharacterDeclaration.Max(unit) with { Rank = rank });
			Check(gated.Skills.UnionBurst.Count == 1 && gated.Skills.Main.Count == main && gated.Skills.Ex.Count == ex, $"Rank {rank} opened the wrong skill slots.");
			Check(gated.UniqueEquipment.Length == (rank < 7 ? 0 : 2), $"Rank {rank} has the wrong unique equipment slots.");
			var defaultLevel = growth.Character(new CharacterDeclaration(unit, 100, 5, rank) { SkillLevels = new(100) });
			Check(defaultLevel.Skills.Main.Count == main && defaultLevel.Skills.Ex.Count == ex, $"Rank {rank} default levels opened the wrong slots.");
		}
		var kept = growth.Character(new CharacterDeclaration(unit, 100, 5, 1) { SkillLevels = new(100, [100, 100], [100]) }).Skills;
		Check(kept.Main.Count == 2 && kept.Ex.Count == 1, "Levels written for locked slots were dropped.");

		// A Max level follows its side's team level, or the cap without one.
		Check(growth.Character(CharacterDeclaration.Max(unit), teamLevel: 300).Level == 300 + Increase(unit), "Max level did not follow the team level.");
		Check(growth.Character(CharacterDeclaration.Max(unit)).Level == teamMax + Increase(unit), "Max level without a team level is not the cap.");

		// The EX skill follows the rarity the battle uses: battle_rarity 4 on a 5-star with rarity change released keeps the base skill.
		long baseEx = Scalar($"SELECT ex_skill_1 FROM unit_skill_data WHERE unit_id={unit}"), evolvedEx = Scalar($"SELECT ex_skill_evolution_1 FROM unit_skill_data WHERE unit_id={unit}");
		var five = new CharacterDeclaration(unit, 300, 5, 30) { SkillLevels = new(300) };
		long Ex(CharacterDeclaration c, bool changeRarity)
		{
			using var scoped = simulator.OpenGrowth(releases with { ChangeRarity = changeRarity });
			return scoped.Character(c).Skills.Ex[0].SkillId;
		}
		Check(evolvedEx > 0 && Ex(five, true) == evolvedEx, "A 5-star character lost its evolved EX skill.");
		Check(Ex(five with { BattleRarity = 4 }, true) == baseEx, "battle_rarity 4 kept the evolved EX skill.");
		Check(Ex(five with { BattleRarity = 4 }, false) == evolvedEx, "battle_rarity applied without the rarity change release.");
		Check(Ex(five with { Rarity = 4 }, true) == baseEx, "A 4-star character used the evolved EX skill.");

		// Declarations without a value are errors: unique equipment below its first rank-up, Max on an inventory serial.
		Reject(() => growth.Character(CharacterDeclaration.Max(unit) with { Level = 1 }), "Accepted unique equipment Max below its first rank-up level.");
		Reject(() => growth.Character(CharacterDeclaration.Max(unit) with { ExEquipment = [new(14, MaxOr.Max, MaxOr.Max, [])] }), "Accepted Max on an inventory serial.");
		Reject(() => growth.Character(new CharacterDeclaration(unit, 1, 5, 1)), "Accepted a declaration without skills.");

		// Defenders follow the opponent's team level; Labyrinth NPCs take the cap, the player's characters the team level.
		var arena = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "arena.json")))!;
		arena["Scenario"]!["OpponentTeamLevel"] = 250;
		arena["Scenario"]!["Battles"]![0]!["Defenders"]!["Slots"]![0] = JsonSerializer.SerializeToNode(CharacterDeclaration.Max(100301), options);
		var arenaRequest = (ArenaRequest)BattleDocument.Parse(arena.ToJsonString(), resources).Scenario;
		Check(arenaRequest.Battles[0].Defenders.Slots[0]!.Level == 250 + Increase(100301), "A defender's Max level did not follow the opponent's team level.");
		Check(simulator.Run(arenaRequest).Settlement is not null, "The expanded arena battle did not run.");
		var lab = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "labyrinth-normal.json")))!;
		var roster = lab["Scenario"]!["Labyrinth"]!["Roster"]!.AsArray();
		int labTeam = lab["Scenario"]!["Player"]!["TeamLevel"]!.GetValue<int>();
		roster.Add(new JsonObject
		{
			["Character"] = JsonSerializer.SerializeToNode(new CharacterDeclaration(100301, 1, 3, 7) { SkillLevels = new(MaxOr.Max) }, options),
			["Source"] = "Npc"
		});
		var player = roster.First(m => m!["Source"]!.GetValue<string>() == "Player")!;
		var npc = roster.First(m => m!["Source"]!.GetValue<string>() == "Npc")!;
		int playerId = player["Character"]!["Id"]!.GetValue<int>(), npcId = npc["Character"]!["Id"]!.GetValue<int>();
		player["Character"]!["Level"] = "Max";
		npc["Character"]!["Level"] = "Max";
		var labRequest = (LabyrinthRequest)BattleDocument.Parse(lab.ToJsonString(), resources).Scenario;
		// Both stay at level-cap stage 0 (written, or the default), so the cap adds nothing.
		Check(labRequest.Labyrinth.Roster.First(m => m.Character.Id == playerId).Character.Level == labTeam
			&& labRequest.Labyrinth.Roster.First(m => m.Character.Id == npcId).Character.Level == teamMax, "Labyrinth Max levels did not follow their sources.");

		// Check reports growth outside the game's limits and never blocks preparation.
		var illegal = resolved with
		{
			Battle = resolved.Battle with
			{
				Party = new BattleParty(growth.Character(new CharacterDeclaration(unit, 999, 5, 1) { SkillLevels = new(100, [100, 100], [100]) }) with
				{
					ClanExEquipment = [new(0, (int)pink, 99999, []), new(0, 0, 0, []), new(0, 0, 0, [])]
				})
			}
		};
		var findings = simulator.Check(illegal);
		foreach (string field in new[] { "Level", "ClanExEquipment[0]", "Skills.Main[0]", "Skills.Ex[0]" })
			Check(findings.Any(f => f.Field == field), "Check missed " + field + ": " + string.Join("; ", findings.Select(f => f.Field + " " + f.Message)));
		simulator.Prepare(illegal);
		Console.WriteLine("Growth declarations: document and C# expansion, per-slot declarations, rank unlocks, team levels, EX evolution and checks passed.");
	}

	private static void Reject(Action action, string message)
	{
		try { action(); }
		catch (Exception error) when (error is InvalidDataException or JsonException or NotSupportedException) { return; }
		throw new Exception(message);
	}

	private static void Check(bool condition, string message)
	{
		if (!condition) throw new Exception(message);
	}
}
