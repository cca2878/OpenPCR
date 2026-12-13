using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace OpenPCR.Host;

/// <summary>
/// Schemas generated from reader records and serializer options. Server-shaped objects accept undeclared fields;
/// readers also check masterdata references and cross-field consistency.
/// </summary>
public static class InputSchemas
{
	/// <summary>File name → schema document.</summary>
	public static IReadOnlyDictionary<string, JsonNode> Export() => new SortedDictionary<string, JsonNode>(StringComparer.Ordinal)
	{
		["battle-request.schema.json"] = Schema<BattleRequest>(BattleRequest.JsonOptions(), BattleRequest.CurrentSchema,
			"Battle request: the player side, device settings, the battle sequence and exactly one mode section (ClanBattle, Labyrinth, Arena or GrandArena). "
			+ "Arena and GrandArena use supplied opponent decks; scene rules select the time limit and background."),
		["battle-document.schema.json"] = Schema<BattleDocument>(BattleDocument.JsonOptions(), BattleDocument.CurrentSchema,
			"Battle request v3: the resource version and one scenario. Scenario.Mode selects ClanBattle, Arena, GrandArena or Labyrinth; "
			+ "the fields are the members of the matching C# request records."),
		["battle-clock.schema.json"] = Schema<BattleClockInput>(BattleClockInput.Options(), BattleClockInput.CurrentSchema,
			"Optional explicit Unity update clock."),
	};

	/// <summary>The exporter does not read element annotations; a collection of nullable references (party slots) admits null items.</summary>
	private static JsonNode AllowNullElements(JsonSchemaExporterContext context, JsonNode schema)
	{
		if (context.PropertyInfo?.AttributeProvider is not PropertyInfo property || schema is not JsonObject { } node || node["items"] is not JsonObject items) return schema;
		var info = new NullabilityInfoContext().Create(property);
		var element = info.ElementType ?? (info.GenericTypeArguments.Length == 1 ? info.GenericTypeArguments[0] : null);
		if (element?.ReadState != NullabilityState.Nullable || items["type"] is not JsonValue type || type.GetValueKind() != JsonValueKind.String) return schema;
		items["type"] = new JsonArray(type.GetValue<string>(), "null");
		return schema;
	}

	private static JsonNode Schema<T>(JsonSerializerOptions options, string? schemaName, string description)
	{
		// Readers reject null where the records are non-nullable; export the same rule on a private copy of the shared options.
		options = new JsonSerializerOptions(options);
		options.TypeInfoResolver ??= new DefaultJsonTypeInfoResolver();
		options.RespectNullableAnnotations = true;
		var node = JsonSchemaExporter.GetJsonSchemaAsNode(options, typeof(T), new JsonSchemaExporterOptions
		{
			TreatNullObliviousAsNonNullable = true,
			TransformSchemaNode = AllowNullElements
		});
		var root = new JsonObject
		{
			["$schema"] = "https://json-schema.org/draft/2020-12/schema",
			["title"] = schemaName ?? typeof(T).Name,
			["description"] = description,
		};
		foreach (var (key, value) in node.AsObject().ToArray()) root[key] = value?.DeepClone();
		if (schemaName is not null) root["properties"]!["Schema"] = new JsonObject { ["const"] = schemaName };
		return root;
	}
}
