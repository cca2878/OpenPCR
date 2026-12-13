using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPCR.Host;

internal static class BattleDocumentTests
{
	internal static void Run(Action<bool, string> check)
	{
		void Reject(string json, string reason)
		{
			bool rejected = false;
			try { BattleDocument.Parse(json); }
			catch (Exception error) when (error is JsonException or InvalidDataException or NotSupportedException or ArgumentException) { rejected = true; }
			check(rejected, reason);
		}

		// The examples are the v3 upgrades of the v2 test requests, written as Runner upgrade writes them.
		var v2Paths = Directory.GetFiles(Path.Combine("tests", "data", "v2"), "*.json").Order(StringComparer.Ordinal).ToArray();
		check(v2Paths.Select(Path.GetFileName).SequenceEqual(Directory.GetFiles(Path.Combine("examples", "battles"), "*.json").Order(StringComparer.Ordinal).Select(Path.GetFileName)),
			"Every v2 test request needs its v3 example.");
		foreach (string path in v2Paths)
		{
			var v2 = BattleRequest.Read(path);
			string example = File.ReadAllText(Path.Combine("examples", "battles", Path.GetFileName(path)));
			string json = v2.Upgrade().ToJson();
			check(example == json + "\n", "Example is not the upgrade of its v2 request: " + path);
			var document = BattleDocument.Parse(example);
			check(document.ToJson() == json, "v3 document does not round-trip: " + path);
			check(BattleDocument.ModeOf(document.Scenario) == JsonNode.Parse(json)!["Scenario"]!["Mode"]!.GetValue<string>(), "Mode differs from the scenario type: " + path);
			check(document.Scenario.GetType() == new BattleSimulator(".", v2.MasterVersion).Import(v2).GetType(), "Upgrade changed the scenario type: " + path);
		}

		// The library forms serialize to their own kinds.
		var hiyori = new BattleCharacter(100101, 100, 3, 7, CharacterSkills.All(100));
		var mapped = new BattleCharacter(100201, 100, 3, 7, CharacterSkills.BySlot(100, [98, 95], [90]));
		var trial = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "trial.json")))!;
		var scenario = BattleDocument.Parse(trial.ToJsonString()).Scenario as ClanBattleRequest ?? throw new InvalidDataException("trial is not a clan scenario");
		var built = BattleDocument.Create("202611101034", scenario with { Battle = scenario.Battle with { Party = new BattleParty(hiyori, mapped) } });
		var node = JsonNode.Parse(built.ToJson())!;
		var slots = node["Scenario"]!["Battle"]!["Party"]!["Slots"]!.AsArray();
		check(slots.Count == 5 && slots[2] is null, "Party slots must be five with explicit empty slots.");
		check(slots[0]!["Skills"]!["Kind"]!.GetValue<string>() == "Levels" && slots[0]!["Skills"]!["Main"] is null, "All(level) must be Levels without Main.");
		check(slots[1]!["Skills"]!["Main"]!.AsArray().Select(v => v!.GetValue<int>()).SequenceEqual([98, 95]), "BySlot levels lost.");
		var reread = BattleDocument.Parse(built.ToJson()).Scenario as ClanBattleRequest;
		check(reread?.Battle.Party.Slots[0]?.Skills is CharacterSkills.Levels { UnionBurst: 100, Main: null }, "Levels did not read back.");

		string Edit(Action<JsonNode> edit) { var copy = trial.DeepClone(); edit(copy); return copy.ToJsonString(); }
		JsonNode Scene(JsonNode doc) => doc["Scenario"]!;
		JsonNode First(JsonNode doc) => Scene(doc)["Battle"]!["Party"]!["Slots"]![0]!;

		// Mode may follow other properties.
		string reordered = Edit(doc =>
		{
			var obj = Scene(doc).AsObject();
			obj.Remove("Mode"); obj.Add("Mode", "ClanBattle");
		});
		check(BattleDocument.Parse(reordered).Scenario is ClanBattleRequest, "Mode must be accepted after other properties.");

		Reject(Edit(doc => doc["Schema"] = "openpcr-battle/v2"), "v2 schema accepted as v3.");
		Reject(Edit(doc => doc["MasterVersion"] = "2026"), "Short master version accepted.");
		Reject(Edit(doc => doc["Extra"] = 1), "Unknown root field accepted.");
		Reject(Edit(doc => Scene(doc).AsObject().Remove("Mode")), "Scenario without Mode accepted.");
		Reject(Edit(doc => Scene(doc)["Mode"] = "Dungeon"), "Unknown Mode accepted.");
		Reject(Edit(doc => Scene(doc)["Mode"] = "Arena"), "Clan scenario fields accepted under Arena.");
		Reject(Edit(doc => Scene(doc)["Extra"] = 1), "Unknown scenario field accepted.");
		Reject(Edit(doc => First(doc)["unit_level"] = 1), "Server field name accepted in a character.");
		Reject(Edit(doc => First(doc).AsObject().Remove("Level")), "Character without Level accepted.");
		Reject(Edit(doc => Scene(doc)["Battle"]!.AsObject().Remove("Seed")), "Battle without Seed accepted.");
		Reject(Edit(doc => Scene(doc)["Player"] = null), "Null Player accepted.");
		Reject(Edit(doc => First(doc)["Skills"]!["Kind"] = "All"), "Unknown skills kind accepted.");
		Reject(Edit(doc => First(doc)["Skills"] = new JsonObject { ["Kind"] = "Levels", ["UnionBurst"] = -1 }), "Negative skill level accepted.");
		Reject(Edit(doc => Scene(doc)["Battle"]!["Party"]!["SupportSlot"] = 1), "Support slot without support accepted.");
		Reject(Edit(doc => Scene(doc)["Battle"]!["Party"]!["Slots"]!.AsArray().Add(null)), "Six party slots accepted.");
		Reject(Edit(doc => Scene(doc)["ClanBattle"]!["BossHp"] = new JsonObject { ["MaxHp"] = 10, ["CurrentHp"] = 5 }), "Trial boss HP accepted.");
		Reject(Edit(doc => Scene(doc)["Settings"]!["FrameRate"] = 45), "Unsupported frame rate accepted.");
		Reject(trial.ToJsonString().Replace("\"Seed\":12345", "\"Seed\":12345,\"Seed\":1"), "Duplicate key accepted.");

		// Records shared with v2 use member names in v3.
		var clan = Edit(doc =>
		{
			Scene(doc)["ClanBattle"]!["Mode"] = "Clan";
			Scene(doc)["ClanBattle"]!["BossHp"] = new JsonObject { ["MaxHp"] = 10, ["CurrentHp"] = 5 };
		});
		check(BattleDocument.Parse(clan).Scenario is ClanBattleRequest { ClanBattle.BossHp.CurrentHp: 5 }, "BossHp member names rejected.");
		Reject(clan.Replace("\"MaxHp\"", "\"max_hp\"").Replace("\"CurrentHp\"", "\"current_hp\""), "v2 boss_hp field names accepted in v3.");

		// The arena scenario has no opening: AUTO and SET follow from the mode.
		var arena = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "arena.json")))!;
		check(Scene(arena)["Opening"] is null && Scene(arena)["Seed"] is not null, "Arena scenario must carry Seed and Speed only.");
		var withOpening = arena.DeepClone();
		Scene(withOpening)["Opening"] = new JsonObject { ["Auto"] = false, ["Speed"] = 1, ["SetUnits"] = new JsonArray() };
		Reject(withOpening.ToJsonString(), "Arena Opening accepted.");
	}
}
