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
		foreach (var (name, schema) in InputSchemas.Export())
			CheckSchema(name, schema, check);

		void Reject(string json, string reason)
		{
			bool rejected = false;
			try { BattleDocument.ParseExplicit(json); }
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
			var document = BattleDocument.ParseExplicit(example);
			check(document.ToJson() == json, "v3 document does not round-trip: " + path);
			check(BattleDocument.ModeOf(document.Scenario) == JsonNode.Parse(json)!["Scenario"]!["Mode"]!.GetValue<string>(), "Mode differs from the scenario type: " + path);
			check(document.Scenario.GetType() == new BattleSimulator(".", v2.MasterVersion).Import(v2).GetType(), "Upgrade changed the scenario type: " + path);
		}

		var legacyV2 = JsonNode.Parse(File.ReadAllText(Path.Combine("tests", "data", "v2", "trial.json")))!;
		var legacyV3 = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "trial.json")))!;
		string currentV2 = BattleRequest.Parse(legacyV2.ToJsonString()).ToJson();
		string currentV3 = BattleDocument.ParseExplicit(legacyV3.ToJsonString()).ToJson();
		foreach (var releases in new[] { legacyV2["Player"]!["Releases"]!, legacyV3["Scenario"]!["Player"]!["Releases"]! })
		{
			releases["ChangeRarity"] = false;
			releases["SkillLevelSync"] = true;
			releases["SlipDamageLogBarrier"] = null;
		}
		check(BattleRequest.Parse(legacyV2.ToJsonString()).ToJson() == currentV2, "v2 retained a retired release switch.");
		check(BattleDocument.ParseExplicit(legacyV3.ToJsonString()).ToJson() == currentV3, "v3 retained a retired release switch.");
		foreach (var releases in new[] { legacyV2["Player"]!["Releases"]!, legacyV3["Scenario"]!["Player"]!["Releases"]! })
		{
			releases["ChangeRarity"] = true;
			releases["SkillLevelSync"] = false;
			releases["SlipDamageLogBarrier"] = true;
		}
		check(BattleRequest.Parse(legacyV2.ToJsonString()).Upgrade().ToJson() == currentV3, "v2 upgrade honored a retired switch.");
		check(BattleDocument.ParseExplicit(legacyV3.ToJsonString()).ToJson() == currentV3, "v3 honored a retired switch.");
		foreach (var releases in new[] { legacyV2["Player"]!["Releases"]!, legacyV3["Scenario"]!["Player"]!["Releases"]! })
		{
			releases["ChangeRarity"] = new JsonObject { ["previous"] = true };
			releases["SkillLevelSync"] = new JsonArray(1, 2);
			releases["SlipDamageLogBarrier"] = "retired";
		}
		check(BattleRequest.Parse(legacyV2.ToJsonString()).Upgrade().ToJson() == currentV3, "v2 failed to ignore arbitrary retired values.");
		check(BattleDocument.ParseExplicit(legacyV3.ToJsonString()).ToJson() == currentV3, "v3 failed to ignore arbitrary retired values.");
		foreach (var (request, upgrade) in new[] { (legacyV2, true), (legacyV3, false) })
		{
			var settings = (upgrade ? request : request["Scenario"]!)["Settings"]!;
			BattleDocument Read() => upgrade ? BattleRequest.Parse(request.ToJsonString()).Upgrade() : BattleDocument.ParseExplicit(request.ToJsonString());
			foreach (var key in new[] { "UbSkipMode", "PlayUbCutIn" })
			{
				settings[key] = true;
				var device = BattleDocument.ParseExplicit(Read().ToJson()).Scenario.Settings;
				check(device.UbSkipMode == (key == "UbSkipMode") && device.PlayUbCutIn == (key == "PlayUbCutIn"),
					$"{key} was lost or changed the other UB preference.");
				settings[key] = false;
				check(Read().ToJson() == currentV3, $"Disabled {key} must be omitted on write.");
				foreach (string invalid in new[] { "null", "1", "\"true\"" })
				{
					settings[key] = JsonNode.Parse(invalid);
					bool rejected = false;
					try { _ = Read(); }
					catch (JsonException) { rejected = true; }
					check(rejected, $"Non-boolean {key} was accepted.");
				}
				settings.AsObject().Remove(key);
			}
			const string talent = nameof(BattleDeviceSettings.TalentFormationBonusConfirm);
			foreach (int mode in new[] { 0, 1, 2 })
			{
				settings[talent] = mode;
				check(BattleDocument.ParseExplicit(Read().ToJson()).Scenario.Settings.TalentFormationBonusConfirm == mode,
					"Formation bonus playback preference was lost.");
			}
			foreach (string invalid in new[] { "-1", "3", "true", "0.5", "\"0\"" })
			{
				settings[talent] = JsonNode.Parse(invalid);
				bool rejected = false;
				try { _ = Read(); }
				catch (Exception error) when (error is JsonException or NotSupportedException) { rejected = true; }
				check(rejected, $"Invalid {talent} was accepted: {invalid}");
			}
			settings.AsObject().Remove(talent);
			check(Read().ToJson() == currentV3, "An omitted formation bonus preference must stay omitted.");
		}

		const string clanSwitch = nameof(BattleReleases.ConnectRankForClanBattle);
		foreach (var (request, upgrade) in new[] { (legacyV2, true), (legacyV3, false) })
		{
			var parent = upgrade ? request : request["Scenario"]!;
			var releases = parent["Player"]!["Releases"]!;
			BattleDocument Read() => upgrade ? BattleRequest.Parse(request.ToJsonString()).Upgrade() : BattleDocument.ParseExplicit(request.ToJsonString());
			releases.AsObject().Remove(clanSwitch);
			check(Read().Scenario.Player.Releases.ConnectRankForClanBattle && Read().ToJson() == currentV3, "An omitted clan-battle release should default to released.");
			foreach (bool released in new[] { true, false })
			{
				releases[clanSwitch] = released;
				var written = Read().ToJson();
				check((bool?)JsonNode.Parse(written)!["Scenario"]!["Player"]!["Releases"]![clanSwitch] == released &&
					BattleDocument.ParseExplicit(written).Scenario.Player.Releases.ConnectRankForClanBattle == released,
					$"{clanSwitch}={released} was not written or changed during a round trip.");
			}
			var character = upgrade ? parent["Player"]!["unit_list"]![0]! : parent["Battle"]!["Party"]!["Slots"]![0]!;
			string rank = upgrade ? "connect_rank" : "ConnectRank";
			character[rank] = 1;
			try { Read(); check(false, "The clan-battle release allowed a nonzero Connect Rank."); }
			catch (NotSupportedException error) { check(error.Message.Contains("ConnectRank", StringComparison.Ordinal), error.Message); }
			character.AsObject().Remove(rank);
			foreach (string invalid in new[] { "null", "0", "1", "\"true\"", "{}", "[]" })
			{
				releases[clanSwitch] = JsonNode.Parse(invalid);
				try { Read(); check(false, $"Accepted {clanSwitch}={invalid}."); }
				catch (JsonException error) { check(error.Message.Contains(clanSwitch, StringComparison.Ordinal), error.Message); }
			}
			releases.AsObject().Remove(clanSwitch);
		}

		// The mixed role bonus is a current input, distinct from the three ignored keys.
		const string roleSwitch = nameof(BattleReleases.UnitRoleMixedDamageUp);
		foreach (var (request, upgrade) in new[] { (legacyV2, true), (legacyV3, false) })
		{
			var releases = (upgrade ? request : request["Scenario"]!)["Player"]!["Releases"]!;
			string Read() => upgrade ? BattleRequest.Parse(request.ToJsonString()).Upgrade().ToJson() : BattleDocument.ParseExplicit(request.ToJsonString()).ToJson();
			releases[roleSwitch] = false;
			check(Read() == currentV3, "Explicitly disabling mixed role damage changed the upgraded document.");
			foreach (string value in new[] { "true", "null", "0", "1", "\"false\"", "{}", "[]" })
			{
				releases[roleSwitch] = JsonNode.Parse(value);
				bool rejected = false;
				try { Read(); }
				catch (NotSupportedException error) when (value == "true" && error.Message.Contains(roleSwitch + "=true", StringComparison.Ordinal))
				{ rejected = true; }
				catch (JsonException error) when (value != "true" && error.Message.Contains(roleSwitch, StringComparison.Ordinal))
				{ rejected = true; }
				check(rejected, $"Missing field-specific rejection for {roleSwitch}={value}.");
			}
			releases.AsObject().Remove(roleSwitch);
			var required = releases["KnightEnhance"]!;
			releases.AsObject().Remove("KnightEnhance");
			try { Read(); check(false, "Omitting KnightEnhance was accepted."); }
			catch (JsonException) { check(true, "Missing KnightEnhance was rejected."); }
			releases["KnightEnhance"] = required;
		}

		legacyV2["Player"]!["Releases"]!["UnknownSwitch"] = false;
		try { BattleRequest.Parse(legacyV2.ToJsonString()); check(false, "v2 accepted an unknown release switch."); }
		catch (JsonException) { check(true, "v2 rejected an unknown release switch."); }
		legacyV3["Scenario"]!["Player"]!["Releases"]!["UnknownSwitch"] = false;
		Reject(legacyV3.ToJsonString(), "A new unknown release switch was ignored.");

		// Products serialize explicit skills without a kind; declarations add SkillLevels and Max.
		var trial = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "trial.json")))!;
		var scenario = BattleDocument.ParseExplicit(trial.ToJsonString()).Scenario as ClanTrialRequest ?? throw new InvalidDataException("trial is not a training-ground scenario");
		var hiyori = scenario.Battle.Party.Slots[0]!;
		var built = BattleDocument.Create("202612311512", scenario with { Battle = scenario.Battle with { Party = new BattleParty(hiyori, hiyori with { Id = 100201 }) } });
		var node = JsonNode.Parse(built.ToJson())!;
		var slots = node["Scenario"]!["Battle"]!["Party"]!["Slots"]!.AsArray();
		check(slots.Count == 5 && slots[2] is null, "Party slots must be five with explicit empty slots.");
		check(slots[0]!["Skills"]!["Kind"] is null && slots[0]!["Skills"]!["UnionBurst"] is JsonArray, "Product skills must be entries without a kind.");
		var declaration = CharacterDeclaration.Max(100101) with { Rank = 7, SkillLevels = new SkillLevels(100, [98, MaxOr.Max], [90]) };
		var declared = JsonSerializer.SerializeToNode(declaration, BattleDocument.SerializerOptions)!;
		check(declared["Level"]!.GetValue<string>() == "Max" && declared["Rank"]!.GetValue<int>() == 7 && declared["Equipment"]!.GetValue<string>() == "Max" && declared["Skills"] is null,
			"Declaration members are not written as Max beside explicit values.");
		check(declared["SkillLevels"]!["UnionBurst"]!.GetValue<int>() == 100 && declared["SkillLevels"]!["Main"]![1]!.GetValue<string>() == "Max",
			"SkillLevels are not written as levels and Max.");
		var reread = declared.Deserialize<CharacterDeclaration>(BattleDocument.SerializerOptions)!;
		check(reread.Level.IsMax && reread.Rank == 7 && reread.Equipment.IsMax && reread.SkillLevels!.Main![1].IsMax && reread.Skills is null, "Declaration did not read back.");
		check(JsonSerializer.SerializeToNode((CharacterDeclaration)hiyori, BattleDocument.SerializerOptions)!.ToJsonString() == JsonSerializer.SerializeToNode(hiyori, BattleDocument.SerializerOptions)!.ToJsonString(),
			"A character lifted to a declaration does not write the character's JSON.");

		string Edit(Action<JsonNode> edit) { var copy = trial.DeepClone(); edit(copy); return copy.ToJsonString(); }
		JsonNode Scene(JsonNode doc) => doc["Scenario"]!;
		JsonNode First(JsonNode doc) => Scene(doc)["Battle"]!["Party"]!["Slots"]![0]!;

		// Mode may follow other properties.
		string reordered = Edit(doc =>
		{
			var obj = Scene(doc).AsObject();
			obj.Remove("Mode"); obj.Add("Mode", "ClanTrial");
		});
		check(BattleDocument.ParseExplicit(reordered).Scenario is ClanTrialRequest, "Mode must be accepted after other properties.");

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
		Reject(Edit(doc => First(doc)["Skills"]!["Kind"] = "Exact"), "A kind accepted on explicit skills.");
		Reject(Edit(doc => First(doc)["Level"] = "Max"), "The explicit reader accepted a declaration.");
		Reject(Edit(doc => Scene(doc)["Battle"]!["Party"]!["SupportSlot"] = 1), "Support slot without support accepted.");
		Reject(Edit(doc => Scene(doc)["Battle"]!["Party"]!["Slots"]!.AsArray().Add(null)), "Six party slots accepted.");
		Reject(Edit(doc => First(doc)["ExEquipment"] = new JsonArray(new JsonObject { ["SerialId"] = 0, ["ExEquipmentId"] = 0, ["EnhancementPt"] = 0, ["SubStatus"] = new JsonArray() })),
			"A single EX slot accepted.");
		Reject(Edit(doc => Scene(doc)["BossHp"] = new JsonObject { ["MaxHp"] = 10, ["CurrentHp"] = 5 }), "Training-ground boss HP accepted.");
		Reject(Edit(doc => Scene(doc)["Settings"]!["FrameRate"] = 45), "Unsupported frame rate accepted.");
		Reject(trial.ToJsonString().Replace("\"Seed\":12345", "\"Seed\":12345,\"Seed\":1"), "Duplicate key accepted.");

		// Records shared with v2 use member names in v3.
		var clan = Edit(doc =>
		{
			Scene(doc)["Mode"] = "ClanBattle";
			Scene(doc).AsObject().Remove("InfinityHp");
			Scene(doc)["BossHp"] = new JsonObject { ["MaxHp"] = 10, ["CurrentHp"] = 5 };
		});
		check(BattleDocument.ParseExplicit(clan).Scenario is ClanBattleRequest { BossHp.CurrentHp: 5 }, "BossHp member names rejected.");
		Reject(Edit(doc => Scene(doc)["Mode"] = "ClanBattle"), "Infinity HP accepted in a clan battle.");
		Reject(clan.Replace("\"MaxHp\"", "\"max_hp\"").Replace("\"CurrentHp\"", "\"current_hp\""), "v2 boss_hp field names accepted in v3.");

		// Both arena modes are duels against one opponent; a duel has no opening: AUTO and SET follow from the mode.
		var arena = JsonNode.Parse(File.ReadAllText(Path.Combine("examples", "battles", "arena.json")))!;
		check(Scene(arena)["Battles"] is JsonArray { Count: 1 } && Scene(arena)["Battles"]![0]!["Opening"] is null && Scene(arena)["Party"] is null,
			"Arena must be one duel with Seed and Speed.");
		var withOpening = arena.DeepClone();
		Scene(withOpening)["Battles"]![0]!["Opening"] = new JsonObject { ["Auto"] = false, ["Speed"] = 1, ["SetUnits"] = new JsonArray() };
		Reject(withOpening.ToJsonString(), "Arena Opening accepted.");
		var twoDuels = arena.DeepClone();
		Scene(twoDuels)["Battles"]!.AsArray().Add(Scene(twoDuels)["Battles"]![0]!.DeepClone());
		Reject(twoDuels.ToJsonString(), "Arena accepted two duels.");
	}

	private static void CheckSchema(string name, JsonNode schema, Action<bool, string> check)
	{
		bool foundReleases = false;
		bool Resolves(string pointer)
		{
			if (!pointer.StartsWith("#/", StringComparison.Ordinal)) return false;
			JsonNode? target = schema;
			foreach (string segment in Uri.UnescapeDataString(pointer[2..]).Split('/'))
			{
				string key = segment.Replace("~1", "/").Replace("~0", "~");
				target = target switch
				{
					JsonObject obj => obj[key],
					JsonArray array when int.TryParse(key, out int index) && (uint)index < array.Count => array[index],
					_ => null
				};
			}
			return target is JsonObject || target?.GetValueKind() is JsonValueKind.True or JsonValueKind.False;
		}

		void Visit(JsonNode? node)
		{
			if (node is JsonArray array)
			{
				foreach (var item in array) Visit(item);
			}
			else if (node is JsonObject obj)
			{
				if (obj["Releases"] is JsonObject releases && releases["properties"] is JsonObject switches)
				{
					foundReleases = true;
					check(releases["additionalProperties"]?.GetValue<bool>() == false, $"{name} must reject unknown release switches.");
					foreach (string key in new[] { "ChangeRarity", "SkillLevelSync", "SlipDamageLogBarrier" })
						check(switches[key] is JsonObject field && field["deprecated"]?.GetValue<bool>() == true &&
							field.All(p => p.Key is "deprecated" or "description"), $"{name} must accept and ignore {key}.");
				}
				if (obj["$ref"] is JsonValue link)
				{
					string pointer = link.GetValue<string>();
					check(Resolves(pointer), $"{name} contains a nonlocal or unresolved schema reference at {node.GetPath()}: {pointer}");
				}
				foreach (var pair in obj) Visit(pair.Value);
			}
		}
		Visit(schema);
		if (name != "battle-clock.schema.json") check(foundReleases, $"{name} has no release switch contract.");
	}
}
