using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPCR.Host;

internal static class EngineBuildTests
{
	internal static void Run(Action<bool, string> check)
	{
		var build = EngineBuild.Current;
		check(build.GameTarget.Contains('/') && build.Version.Length > 0, "The build has no version or game target: " + build);
		check(build.ToString() == "OpenPCR " + build.Version + " (" + build.GameTarget + ")", "Unexpected display form: " + build);
		var scenario = BattleDocument.ParseExplicit(File.ReadAllText("examples/battles/trial.json")).Scenario;
		var document = BattleResultDocument.From(scenario, new(BattleSequenceStatus.Completed, Array.Empty<BattleWaveResult>(), null));
		var node = JsonNode.Parse(document.ToJson())!.AsObject();
		check(node["Engine"]?["Version"]?.GetValue<string>() == build.Version && node["Engine"]?["GameTarget"]?.GetValue<string>() == build.GameTarget,
			"The v3 result does not carry the engine build: " + node["Engine"]);

		node["Engine"]!["Version"] = "0.9.0";
		var previous = node.Deserialize<BattleResultDocument>(BattleResultDocument.SerializerOptions)!;
		check(previous.Engine?.Version == "0.9.0", "Reading a result replaced the recorded version.");
		node.Remove("Engine");
		var legacy = node.Deserialize<BattleResultDocument>(BattleResultDocument.SerializerOptions)!;
		check(legacy.Engine is null && JsonNode.DeepEquals(node, JsonNode.Parse(legacy.ToJson())),
			"An older v3 result acquired the reader's build.");
	}
}
