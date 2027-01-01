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
			"Battle request v3: the resource version and one scenario. Scenario.Mode selects ClanBattle, ClanTrial, Arena, GrandArena or Labyrinth; "
			+ "the fields are the members of the matching C# request records. Characters may be written as CharacterDeclaration and "
			+ "Player.TeamLevel and ReadStoryIds as \"Max\"; readers expand them with the deployed masterdata."),
		["battle-clock.schema.json"] = Schema<BattleClockInput>(BattleClockInput.Options(), BattleClockInput.CurrentSchema,
			"Optional explicit Unity update clock."),
	};

	private static JsonNode Transform(JsonSchemaExporterContext context, JsonNode schema) => context.PropertyInfo?.AttributeProvider switch
	{
		PropertyInfo { Name: nameof(BattleReleases.UnitRoleMixedDamageUp) } p when p.DeclaringType == typeof(BattleReleases) => new JsonObject { ["const"] = false },
		PropertyInfo { GetMethod: null, Name: "ConnectRank" or "ConnectRankLimit" } => new JsonObject { ["const"] = 0 },
		PropertyInfo { GetMethod: null, Name: "IsSpecialized" } => new JsonObject { ["enum"] = new JsonArray(false, 0) },
		_ => AllowNullElements(context, Declarations(context, MaxDeclarations(context, schema)))
	};

	/// <summary>Readers accept a declaration wherever a character appears, and Max for the player's team level and stories.</summary>
	private static JsonNode Declarations(JsonSchemaExporterContext context, JsonNode schema)
	{
		if (context.TypeInfo.Type == typeof(BattleCharacter))
			return JsonSchemaExporter.GetJsonSchemaAsNode(context.TypeInfo.Options, typeof(CharacterDeclaration), ExporterOptions);
		if (context.PropertyInfo is { } property && property.DeclaringType == typeof(BattlePlayer) && property.Name is "TeamLevel" or "ReadStoryIds")
			return new JsonObject { ["anyOf"] = new JsonArray(schema.DeepClone(), new JsonObject { ["const"] = MaxOr.Name }) };
		return schema;
	}

	/// <summary><see cref="MaxOr{T}"/> and <see cref="MaxList{T}"/> have converters, which the exporter describes as any value.</summary>
	private static JsonNode MaxDeclarations(JsonSchemaExporterContext context, JsonNode schema)
	{
		var type = context.TypeInfo.Type;
		if (!type.IsGenericType) return schema;
		var definition = type.GetGenericTypeDefinition();
		if (definition != typeof(MaxOr<>) && definition != typeof(MaxList<>)) return schema;
		var element = type.GetGenericArguments()[0];
		var value = JsonSchemaExporter.GetJsonSchemaAsNode(context.TypeInfo.Options, definition == typeof(MaxOr<>) ? element : element.MakeArrayType(), ExporterOptions);
		return new JsonObject { ["anyOf"] = new JsonArray(value, new JsonObject { ["const"] = MaxOr.Name }) };
	}

	private static JsonSchemaExporterOptions ExporterOptions => new() { TreatNullObliviousAsNonNullable = true, TransformSchemaNode = Transform };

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
		var node = JsonSchemaExporter.GetJsonSchemaAsNode(options, typeof(T), ExporterOptions);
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
