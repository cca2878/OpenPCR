using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace OpenPCR.PrefabExtractor;

/// <summary>One client mapping. Resolve column hashes within their own table.</summary>
internal sealed partial class Rainbow
{
	internal sealed record Mapping(string Name, Dictionary<string, string> Columns);
	private readonly Dictionary<string, Mapping> tables = new(StringComparer.Ordinal);
	private static readonly Lazy<Rainbow> builtin = new(() =>
	{
		using var stream = typeof(Rainbow).Assembly.GetManifestResourceStream("OpenPCR.PrefabExtractor.rainbow.json")
			?? throw new InvalidDataException("Missing embedded rainbow.json");
		return Parse(stream);
	});
	internal static Rainbow Builtin => builtin.Value;
	internal Mapping? Lookup(string table) => tables.GetValueOrDefault(table);
	internal IEnumerable<Mapping> Tables => tables.Values;

	[GeneratedRegex(@"\Av1_[0-9a-f]{64}\z")]
	internal static partial Regex TableHash();
	[GeneratedRegex(@"\A[0-9a-f]{64}\z")]
	internal static partial Regex ColumnHash();
	[GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
	private static partial Regex Identifier();

	internal static Rainbow Load(string? path)
	{
		if (path == null) return Builtin;
		using var stream = File.OpenRead(path);
		return Parse(stream);
	}

	internal static Rainbow Parse(Stream stream)
	{
		using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowDuplicateProperties = false });
		if (document.RootElement.ValueKind != JsonValueKind.Object)
			throw new InvalidDataException("Expected a Rainbow object");
		var result = new Rainbow();
		foreach (var entry in document.RootElement.EnumerateObject())
		{
			if (!TableHash().IsMatch(entry.Name) || entry.Value.ValueKind != JsonValueKind.Object)
				throw new InvalidDataException("Invalid Rainbow table: " + entry.Name);
			string? name = null;
			var columns = new Dictionary<string, string>(StringComparer.Ordinal);
			var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var field in entry.Value.EnumerateObject())
			{
				if (field.Value.ValueKind != JsonValueKind.String || field.Value.GetString() is not { } value || !Identifier().IsMatch(value))
					throw new InvalidDataException("Invalid Rainbow identifier for " + field.Name);
				if (field.Name == "--table_name") name = value;
				else
				{
					if (!ColumnHash().IsMatch(field.Name)) throw new InvalidDataException("Invalid Rainbow column: " + field.Name);
					if (!targets.Add(value)) throw new InvalidDataException($"Duplicate Rainbow column {value} in {entry.Name}");
					columns.Add(field.Name, value);
				}
			}
			if (name == null || name.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase))
				throw new InvalidDataException("Missing or invalid --table_name for " + entry.Name);
			result.tables.Add(entry.Name, new Mapping(name, columns));
		}
		if (result.tables.Count == 0) throw new InvalidDataException("Empty Rainbow mapping");
		return result;
	}
}
