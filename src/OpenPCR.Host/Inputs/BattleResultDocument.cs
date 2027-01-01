using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace OpenPCR.Host;

/// <summary>One battle of a v3 result. Settlement carries a Kind discriminator; Next is the following EX party's start state.</summary>
public sealed record BattleResultEntry(int Index, BattleResult Battle, BattleSettlement? Settlement, LabyrinthExState? Next);

/// <summary>
/// Result document <c>openpcr-battle-result/v3</c> of a v3 request. Mode repeats the request's scenario type and Status is the
/// sequence status; Outcome is the Grand Arena score or the Labyrinth EX finish once the run has completed.
/// </summary>
public sealed record BattleResultDocument(string Schema, string Mode, BattleSequenceStatus Status, IReadOnlyList<BattleResultEntry> Battles, BattleOutcome? Outcome)
{
	public const string CurrentSchema = "openpcr-battle-result/v3";

	/// <summary>The producing build, or null when the source document did not record it.</summary>
	[JsonPropertyOrder(1)]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public EngineBuild? Engine { get; init; }

	public static BattleResultDocument From(BattleScenario scenario, BattleSequenceResult result)
	{
		ArgumentNullException.ThrowIfNull(scenario); ArgumentNullException.ThrowIfNull(result);
		return new(CurrentSchema, BattleDocument.ModeOf(scenario), result.Status,
			result.Battles.Select(b => new BattleResultEntry(b.Index, b.Battle, b.Settlement, b.Next)).ToArray(), result.Outcome)
		{ Engine = EngineBuild.Current };
	}

	public string ToJson() => JsonSerializer.Serialize(this, BattleDocument.ResultOptions());

	/// <summary>The read-only v3 serializer options of results, for v3 values such as an EX start state.</summary>
	public static JsonSerializerOptions SerializerOptions => BattleDocument.ResultOptions();

	/// <summary>Settlement and outcome kinds, written only by v3 documents. Nested schema names in settlements are dropped.</summary>
	internal static void DescribeResults(JsonTypeInfo info)
	{
		if (info.Type == typeof(BattleSettlement))
			info.PolymorphismOptions = Kinds(
				(typeof(ClanBattleSettlement), "ClanBattle"),
				(typeof(ArenaWaveSettlement), "Arena"),
				(typeof(LabyrinthBattleSettlement), "Labyrinth"),
				(typeof(LabyrinthExBattleSettlement), "LabyrinthEx"));
		else if (info.Type == typeof(BattleOutcome))
			info.PolymorphismOptions = Kinds((typeof(ArenaSeriesOutcome), "ArenaSeries"), (typeof(LabyrinthExFinishRequest), "LabyrinthExFinish"));
		else if (typeof(BattleSettlement).IsAssignableFrom(info.Type) && info.Kind == JsonTypeInfoKind.Object)
			for (int i = info.Properties.Count - 1; i >= 0; i--)
				if (info.Properties[i].Name == "Schema") info.Properties.RemoveAt(i);
	}

	private static JsonPolymorphismOptions Kinds(params (Type Type, string Name)[] kinds)
	{
		var options = new JsonPolymorphismOptions { TypeDiscriminatorPropertyName = "Kind" };
		foreach (var (type, name) in kinds) options.DerivedTypes.Add(new JsonDerivedType(type, name));
		return options;
	}
}
