using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>
/// Battle request <c>openpcr-battle/v3</c>: the resource version and one <see cref="BattleScenario"/>. The JSON shape is the
/// scenario's records: property names are the C# member names, <c>Mode</c> selects the scenario type and every object
/// rejects unknown fields.
/// </summary>
public sealed record BattleDocument(string Schema, string MasterVersion, BattleScenario Scenario)
{
	public const string CurrentSchema = "openpcr-battle/v3";

	public static BattleDocument Create(string masterVersion, BattleScenario scenario) => new(CurrentSchema, masterVersion, scenario);

	/// <summary>
	/// Read a v3 document against the deployed resources of its MasterVersion. Declarations (<see cref="CharacterDeclaration"/>
	/// members, SkillLevels, a Max team level or stories) are expanded with that masterdata; the result is explicit.
	/// </summary>
	public static BattleDocument Read(string path, string resources) => Parse(File.ReadAllText(path), resources);
	/// <inheritdoc cref="Read(string, string)"/>
	public static BattleDocument Parse(string json, string resources)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(resources);
		var root = Root(json);
		string version = root["MasterVersion"] is JsonValue value && value.TryGetValue(out string? text) ? text : throw new InvalidDataException("MasterVersion is required.");
		if (!ResourceDatabases.IsMasterVersion(version)) throw new InvalidDataException("MasterVersion must be twelve digits.");
		using (var master = ResourceDatabases.OpenMaster(resources, version))
			if (root["Scenario"] is JsonObject scenario) GrowthResolver.ExpandScenario(scenario, new GrowthMasterData(master), JsonOptions());
		return FromNode(root);
	}

	/// <summary>A document already free of declarations; the members are read as explicit values.</summary>
	internal static BattleDocument ParseExplicit(string json) => FromNode(Root(json));

	private static JsonObject Root(string json)
	{
		using (var document = JsonDocument.Parse(json)) JsonInputValidation.RejectDuplicateProperties(document.RootElement);
		var root = JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException("A battle document is a JSON object.");
		if (root["Schema"] is not JsonValue schema || !schema.TryGetValue(out string? name) || name != CurrentSchema)
			throw new InvalidDataException("Unsupported battle document schema: " + (root["Schema"]?.ToJsonString() ?? "(none)"));
		return root;
	}

	private static BattleDocument FromNode(JsonObject root)
	{
		var result = root.Deserialize<BattleDocument>(JsonOptions()) ?? throw new InvalidDataException("Battle document is null.");
		result.Validate();
		return result;
	}
	public string ToJson() { Validate(); return JsonSerializer.Serialize(this, JsonOptions()); }

	/// <summary>Structural checks that need no resources; masterdata-dependent checks run while planning.</summary>
	public void Validate()
	{
		if (Schema != CurrentSchema) throw new InvalidDataException("Unsupported battle document schema: " + Schema);
		if (!ResourceDatabases.IsMasterVersion(MasterVersion)) throw new InvalidDataException("MasterVersion must be twelve digits.");
		if (Scenario is null) throw new InvalidDataException("Scenario is required.");
		Scenario.Validate();
	}

	/// <summary>The discriminator written as <c>Mode</c> for a scenario type.</summary>
	public static string ModeOf(BattleScenario scenario) => scenario switch
	{
		ClanBattleRequest => "ClanBattle",
		ClanTrialRequest => "ClanTrial",
		ArenaRequest => "Arena",
		GrandArenaRequest => "GrandArena",
		LabyrinthRequest => "Labyrinth",
		_ => throw new NotSupportedException("Unknown battle scenario.")
	};

	/// <summary>Whether a request text declares this schema; v2 and v3 are told apart by the root Schema value.</summary>
	public static bool Declares(JsonElement root) =>
		root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Schema", out var schema) && schema.ValueKind == JsonValueKind.String && schema.GetString() == CurrentSchema;

	/// <summary>The read-only v3 serializer options of requests, for embedding v3 values in another document.</summary>
	public static JsonSerializerOptions SerializerOptions => jsonOptions;
	internal static JsonSerializerOptions JsonOptions() => jsonOptions;
	private static readonly JsonSerializerOptions jsonOptions = CreateOptions(input: true);
	internal static JsonSerializerOptions ResultOptions() => resultOptions;
	// Results carry Native settlement records whose state is in public fields and whose nullability is not annotated.
	private static readonly JsonSerializerOptions resultOptions = CreateOptions(input: false);

	private static JsonSerializerOptions CreateOptions(bool input)
	{
		var resolver = new DefaultJsonTypeInfoResolver { Modifiers = { UseMemberNames, BattleResultDocument.DescribeResults } };
		// Results keep every null, as v2 results did.
		if (input) resolver.Modifiers.Add(OmitOptionalNulls);
		var options = new JsonSerializerOptions
		{
			WriteIndented = true,
			IncludeFields = !input,
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
			RespectNullableAnnotations = input,
			RespectRequiredConstructorParameters = true,
			AllowOutOfOrderMetadataProperties = true,
			Converters = { new JsonStringEnumConverter() },
			TypeInfoResolver = resolver
		};
		options.MakeReadOnly(populateMissingResolver: true);
		return options;
	}

	/// <summary>
	/// A null is written only for a constructor parameter without a default value, which the reader requires; optional
	/// members are omitted while null.
	/// </summary>
	private static void OmitOptionalNulls(JsonTypeInfo info)
	{
		if (info.Kind != JsonTypeInfoKind.Object) return;
		foreach (var property in info.Properties)
		{
			bool nullable = !property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) is not null;
			if (nullable && property.ShouldSerialize is null && property.AssociatedParameter is not { HasDefaultValue: false })
				property.ShouldSerialize = static (_, value) => value is not null;
		}
	}

	/// <summary>
	/// v3 names every property after its C# member. Some records are shared with v2 and carry server field names
	/// (<c>max_hp</c>, <c>relic_id</c>); v3 does not use them.
	/// </summary>
	private static void UseMemberNames(JsonTypeInfo info)
	{
		if (info.Kind != JsonTypeInfoKind.Object) return;
		foreach (var property in info.Properties)
			if (property.AttributeProvider is MemberInfo member && member.GetCustomAttribute<JsonPropertyNameAttribute>() is not null)
				property.Name = member.Name;
	}
}
