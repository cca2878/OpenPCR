using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPCR.Host;
using OpenPCR.ServerImport;

internal static class ServerImportTests
{
	internal static void Run(Action<bool, string> check)
	{
		void Reject(Action action, string reason)
		{
			bool rejected = false;
			try { action(); }
			catch (Exception error) when (error is InvalidDataException or NotSupportedException or JsonException or ArgumentException) { rejected = true; }
			check(rejected, reason);
		}
		ServerResponse Envelope(JsonNode data, long? time = 1_800_000_000) => ServerResponse.Parse(new JsonObject
		{
			["data_headers"] = time is { } t ? new JsonObject { ["servertime"] = t } : new JsonObject(),
			["data"] = data.DeepClone()
		}.ToJsonString());

		// load/index from the trial example's server-shaped player, with release times around the server time.
		var player = JsonNode.Parse(File.ReadAllText(Path.Combine("tests", "data", "v2", "trial.json")))!["Player"]!;
		var load = player.DeepClone().AsObject();
		load.Remove("Releases");
		load["chr"] = 1_700_000_000; load["cbslf"] = 1_900_000_000;
		var home = new JsonObject { ["quest_list"] = new JsonArray(new JsonObject { ["quest_id"] = 11002006, ["clear_flg"] = 3 }) };
		var account = ServerAccount.Read(Envelope(load), Envelope(home));
		check(account.ServerTime == 1_800_000_000 && account.Player.Releases is { ChangeRarity: true, SkillLevelSync: false, SlipDamageLogBarrier: false, KnightEnhance: true },
			"Release switches were not judged at load/index servertime.");
		check(ServerAccount.Read(Envelope(load), Envelope(home), serverTime: 1_950_000_000).Player.Releases.SkillLevelSync, "Explicit server time ignored.");
		check(account.Units.Keys.SequenceEqual(player["unit_list"]!.AsArray().Select(u => (int)u!["id"]!)), "Owned characters lost.");

		// The three file forms give the same data; only an envelope carries the server time.
		var recorded = ServerResponse.Parse(new JsonObject { ["path"] = "load/index", ["response"] = new JsonObject { ["data_headers"] = new JsonObject { ["servertime"] = 5 }, ["data"] = load.DeepClone() } }.ToJsonString());
		var bare = ServerResponse.Parse(load.ToJsonString());
		check(recorded.ServerTime == 5 && bare.ServerTime is null && bare.Data.GetProperty("errm").GetInt32() == recorded.Data.GetProperty("errm").GetInt32(), "Response forms differ.");
		Reject(() => ServerAccount.Read(bare, Envelope(home)), "Release switches judged without a server time.");
		Reject(() => ServerResponse.Parse(new JsonObject { ["data"] = new JsonObject { ["server_error"] = new JsonObject { ["status"] = 3 } }, ["data_headers"] = new JsonObject() }.ToJsonString()), "Server error accepted as data.");
		Reject(() => ServerAccount.Read(Envelope(load), Envelope(new JsonObject())), "home/index without quest_list accepted.");
		var noLevel = load.DeepClone().AsObject(); noLevel.Remove("user_info");
		Reject(() => ServerAccount.Read(Envelope(noLevel), Envelope(home)), "load/index without user_info accepted.");

		// Labyrinth: owned USER, NPC with its unit_data, omitted enhancement list.
		int owned = account.Units.Keys.First();
		var npcUnit = player["unit_list"]![0]!.DeepClone(); npcUnit["id"] = 100201; npcUnit["bonus_param"] = new JsonArray();
		JsonObject Resume(JsonNode? status = null) => new()
		{
			["alpha_rupee"] = 120,
			["status"] = status ?? new JsonObject { ["type"] = 5, ["quest_id"] = 770110101 },
			["unit_list"] = new JsonArray(new JsonObject { ["unit_id"] = owned, ["unit_type"] = 1 }, new JsonObject { ["unit_id"] = 100201, ["unit_type"] = 2, ["unit_data"] = npcUnit.DeepClone() }),
			["relic_list"] = new JsonArray(new JsonObject { ["relic_id"] = 10001, ["effected_count"] = 0, ["enable"] = 1 })
		};
		var top = new JsonObject { ["difficulty"] = 2 };
		var context = ServerLabyrinth.Context(account, Envelope(top), Envelope(Resume()));
		check(context.QuestId == 770110101 && context.Difficulty == 2 && context.AlphaRupee == 120 && context.EnhanceNodes.Length == 0 &&
			context.Roster.Select(m => m.Source).SequenceEqual([LabyrinthUnitSource.Player, LabyrinthUnitSource.Npc]) && context.Roster[1].Character.Bonus is not null,
			"Labyrinth context mismatch.");
		Reject(() => ServerLabyrinth.Context(account, Envelope(top), Envelope(Resume(new JsonObject { ["type"] = 0 }))), "Labyrinth quest guessed without status.");
		check(ServerLabyrinth.Context(account, Envelope(top), Envelope(Resume(new JsonObject { ["type"] = 0 })), questId: 770110201).QuestId == 770110201, "Explicit quest ignored.");
		var stranger = Resume(); stranger["unit_list"]![0]!["unit_id"] = 999901;
		Reject(() => ServerLabyrinth.Context(account, Envelope(top), Envelope(stranger)), "Unowned USER member accepted.");
		var bareNpc = Resume(); bareNpc["unit_list"]![1]!.AsObject().Remove("unit_data");
		Reject(() => ServerLabyrinth.Context(account, Envelope(top), Envelope(bareNpc)), "NPC without unit_data accepted.");
		var unknownType = Resume(); unknownType["unit_list"]![0]!["unit_type"] = 3;
		Reject(() => ServerLabyrinth.Context(account, Envelope(top), Envelope(unknownType)), "Unknown unit_type accepted.");

		// EX seeds: one per nonempty party in order; trailing empty parties are not played.
		var opening = new BattleOpening(false, 1, []);
		var start = Envelope(new JsonObject { ["seed_list"] = new JsonArray(11, 22) });
		var rounds = ServerLabyrinth.ExRounds(start, [([owned, 0, 0, 0, 0], opening), ([100201, 0, 0, 0, 0], opening), ([0, 0, 0, 0, 0], opening)]);
		check(rounds.Select(r => r.Seed).SequenceEqual([11, 22]), "EX seeds misassigned.");
		Reject(() => ServerLabyrinth.ExRounds(start, [([owned, 0, 0, 0, 0], opening), ([0, 0, 0, 0, 0], opening), ([100201, 0, 0, 0, 0], opening)]), "Gap between EX parties accepted.");
		Reject(() => ServerLabyrinth.ExRounds(start, [([owned, 0, 0, 0, 0], opening)]), "EX seed count mismatch accepted.");

		// Arena: the selected opponent by viewer, and Grand Arena waves in order.
		var deck = JsonNode.Parse(File.ReadAllText(Path.Combine("tests", "data", "v2", "arena.json")))!["Battles"]![0]!["Opponent"]!["arena_deck"]!;
		var search = Envelope(new JsonObject { ["search_opponent"] = new JsonArray(new JsonObject { ["viewer_id"] = 42, ["team_level"] = 150, ["arena_deck"] = deck.DeepClone() }) });
		var opponent = ServerArena.Opponent(search, 42);
		check(opponent.TeamLevel == 150 && opponent.Defenders.Slots.Count(s => s is not null) == deck.AsArray().Count && opponent.Enhancements is null, "Arena opponent mismatch.");
		Reject(() => ServerArena.Opponent(search, 43), "Unknown opponent viewer accepted.");
		JsonObject Wave(int number) => new() { ["wave_num"] = number, ["seed"] = number * 10, ["vs_user_arena_deck"] = deck.DeepClone() };
		var grand = ServerArena.GrandOpponent(Envelope(new JsonObject { ["opponent_team_level"] = 150, ["wave_info_list"] = new JsonArray(Wave(2), Wave(1)) }));
		check(grand.Waves.Select(w => w.Seed).SequenceEqual([10, 20]) && grand.Enhancements.Roles.Count == 0, "Grand Arena waves not ordered.");
		Reject(() => ServerArena.GrandOpponent(Envelope(new JsonObject { ["opponent_team_level"] = 150, ["wave_info_list"] = new JsonArray(Wave(1), Wave(3)) })), "Missing Grand Arena wave accepted.");

		// Training support by character ID; the light payload reads the levels of a full unit record.
		var supportUnit = player["unit_list"]![0]!.DeepClone(); supportUnit["id"] = 100301;
		var lent = new JsonObject { ["owner_viewer_id"] = 7, ["unit_data"] = supportUnit.DeepClone() };
		var again = new JsonObject { ["owner_viewer_id"] = 8, ["unit_data"] = supportUnit.DeepClone() };
		again["unit_data"]!["unit_level"] = 90;
		var list = Envelope(new JsonObject { ["support_unit_list"] = new JsonArray(lent, again) });
		check(ServerTrial.Support(list, 100301, 8).UnitLevel == 90, "Support owner ignored.");
		Reject(() => ServerTrial.Support(list, 100301), "Ambiguous support accepted without an owner.");
		Reject(() => ServerTrial.Support(list, 100401), "Unknown support accepted.");

		// The server sends some lists as maps keyed 0..n-1 with a nil key; they read as lists. Other numbered maps stay maps.
		var mapped = ServerResponse.Parse("""{"data_headers":{"servertime":1},"data":{"null":1,"deck":{"null":1,"0":{"id":1},"1":{"id":2}},"ids":{"1":5,"2":6}}}""");
		check(mapped.Data.GetProperty("deck").ValueKind == JsonValueKind.Array && mapped.Data.GetProperty("deck")[1].GetProperty("id").GetInt32() == 2 &&
			mapped.Data.GetProperty("ids").ValueKind == JsonValueKind.Object, "Index-keyed maps misread.");
	}
}
