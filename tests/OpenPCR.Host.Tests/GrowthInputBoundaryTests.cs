using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPCR.Growth;
using OpenPCR.Host;
using OpenPCR.ServerImport;

internal static class GrowthInputBoundaryTests
{
	internal static void Run(Action<bool, string> check)
	{
		// Each case must accept absent or zero values without changing the product, and reject active values.
		void Probe(JsonNode unit, JsonNode slot, Func<string> read, bool wire = false)
		{
			string rank = wire ? "connect_rank" : "ConnectRank";
			string limit = wire ? "connect_rank_limit" : "ConnectRankLimit";
			string flag = wire ? "is_specialized" : "IsSpecialized";
			string baseline = read();
			unit[rank] = 0;
			unit[limit] = 0;
			slot[flag] = false;
			check(read() == baseline, "Zero rank or false specialization changed the result.");
			slot[flag] = 0;
			check(read() == baseline, "Zero specialization changed the result.");

			void Reject(JsonNode owner, string key, JsonNode value)
			{
				owner[key] = value;
				bool rejected = false;
				try { read(); }
				catch (NotSupportedException error) when (error.Message.Contains(key, StringComparison.Ordinal)) { rejected = true; }
				check(rejected, $"Unsupported growth input accepted: {key} = {value}.");
				owner[key] = 0;
			}
			Reject(unit, rank, 1);
			Reject(unit, limit, -1);
			Reject(unit, limit, 3);
			Reject(slot, flag, true);
			Reject(slot, flag, 1);
		}

		var request = JsonNode.Parse(File.ReadAllText(Path.Combine("tests", "data", "v2", "trial.json")))!;
		var unit = request["Player"]!["unit_list"]![0]!;
		unit["unique_equip_slot"] = new JsonArray(new JsonObject { ["id"] = 123, ["is_slot"] = true });
		Probe(unit, unit["unique_equip_slot"]![0]!, () => BattleRequest.Parse(request.ToJsonString()).ToJson(), wire: true);

		var support = new JsonObject { ["support_unit_list"] = new JsonArray(new JsonObject { ["unit_data"] = unit.DeepClone() }) };
		var light = support["support_unit_list"]![0]!["unit_data"]!;
		RawSupportUnit ImportSupport() => ServerTrial.Support(ServerResponse.Parse(support.ToJsonString()), 100101);
		Probe(light, light["unique_equip_slot"]![0]!, () => JsonSerializer.Serialize(ImportSupport()), wire: true);
		var rawSupport = JsonSerializer.SerializeToNode(ImportSupport())!;
		Probe(rawSupport, rawSupport["UniqueEquipSlots"]![0]!, () => JsonSerializer.Serialize(rawSupport.Deserialize<RawSupportUnit>()));

		var document = JsonNode.Parse(BattleRequest.Parse(request.ToJsonString()).Upgrade().ToJson())!;
		var character = document["Scenario"]!["Battle"]!["Party"]!["Slots"]![0]!;
		Probe(character, character["UniqueEquipment"]![0]!, () => BattleDocument.ParseExplicit(document.ToJsonString()).ToJson());
		var declaration = character.DeepClone();
		declaration["Rank"] = "Max";
		Probe(declaration, declaration["UniqueEquipment"]![0]!, () =>
			JsonSerializer.Serialize(declaration.Deserialize<CharacterDeclaration>(BattleDocument.SerializerOptions), BattleDocument.SerializerOptions));

		var rawUnit = JsonSerializer.SerializeToNode(character.Deserialize<BattleCharacter>(BattleDocument.SerializerOptions)!.ToRaw())!;
		Probe(rawUnit, rawUnit["UniqueEquipSlots"]![0]!, () => JsonSerializer.Serialize(rawUnit.Deserialize<RawUnit>()));
	}
}
