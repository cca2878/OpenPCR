using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenPCR.Host;

/// <summary>
/// A declared growth value: explicit, or <see cref="MaxOr.Max"/>, the maximum the deployed masterdata allows.
/// <see cref="GrowthResolver"/> expands it into the explicit value. JSON writes the value itself or the string <c>"Max"</c>.
/// </summary>
[JsonConverter(typeof(MaxOrConverterFactory))]
public readonly struct MaxOr<T> : IEquatable<MaxOr<T>>
{
	private readonly T value;
	private MaxOr(bool isMax, T value) { IsMax = isMax; this.value = value; }

	public bool IsMax { get; }
	/// <summary>The explicit value. Throws for an unresolved <see cref="MaxOr.Max"/>.</summary>
	public T Value => IsMax ? throw new InvalidOperationException("The value is declared as Max and has not been resolved.") : value;

	public static implicit operator MaxOr<T>(T value) => new(false, value);
	public static implicit operator MaxOr<T>(MaxOr.Token _) => new(true, default!);

	public bool Equals(MaxOr<T> other) => IsMax == other.IsMax && EqualityComparer<T>.Default.Equals(value, other.value);
	public override bool Equals(object? obj) => obj is MaxOr<T> other && Equals(other);
	public override int GetHashCode() => IsMax ? 1 : HashCode.Combine(value);
	public static bool operator ==(MaxOr<T> left, MaxOr<T> right) => left.Equals(right);
	public static bool operator !=(MaxOr<T> left, MaxOr<T> right) => !left.Equals(right);
	public override string ToString() => IsMax ? MaxOr.Name : value?.ToString() ?? "";
}

public static class MaxOr
{
	internal const string Name = "Max";
	/// <summary>The maximum for the deployed masterdata; converts to any <see cref="MaxOr{T}"/>.</summary>
	public static Token Max => default;
	public readonly struct Token { }
}

internal sealed class MaxOrConverterFactory : JsonConverterFactory
{
	public override bool CanConvert(Type typeToConvert) => typeToConvert.IsGenericType &&
		typeToConvert.GetGenericTypeDefinition() is var definition && (definition == typeof(MaxOr<>) || definition == typeof(MaxList<>));
	public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
		=> (JsonConverter)Activator.CreateInstance((typeToConvert.GetGenericTypeDefinition() == typeof(MaxOr<>) ? typeof(Converter<>) : typeof(ListConverter<>))
			.MakeGenericType(typeToConvert.GetGenericArguments()[0]))!;

	private sealed class ListConverter<T> : JsonConverter<MaxList<T>>
	{
		public override bool HandleNull => true;
		public override MaxList<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType == JsonTokenType.String)
				return reader.ValueTextEquals(MaxOr.Name) ? MaxOr.Max : throw new JsonException($"Expected an array or \"{MaxOr.Name}\".");
			if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException($"Expected an array or \"{MaxOr.Name}\".");
			return JsonSerializer.Deserialize<T[]>(ref reader, options)!;
		}
		public override void Write(Utf8JsonWriter writer, MaxList<T> value, JsonSerializerOptions options)
		{
			if (value.IsMax) writer.WriteStringValue(MaxOr.Name);
			else JsonSerializer.Serialize(writer, value.Items.ToArray(), options);
		}
	}

	private sealed class Converter<T> : JsonConverter<MaxOr<T>>
	{
		public override bool HandleNull => true;
		public override MaxOr<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType == JsonTokenType.String && typeof(T) != typeof(string))
				return reader.ValueTextEquals(MaxOr.Name) ? MaxOr.Max : throw new JsonException($"Expected a value or \"{MaxOr.Name}\".");
			if (reader.TokenType == JsonTokenType.Null) throw new JsonException($"Expected a value or \"{MaxOr.Name}\", not null.");
			return JsonSerializer.Deserialize<T>(ref reader, options) ?? throw new JsonException($"Expected a value or \"{MaxOr.Name}\", not null.");
		}
		public override void Write(Utf8JsonWriter writer, MaxOr<T> value, JsonSerializerOptions options)
		{
			if (value.IsMax) writer.WriteStringValue(MaxOr.Name);
			else JsonSerializer.Serialize(writer, value.Value, options);
		}
	}
}

/// <summary>
/// A declared list: explicit, or the maximum the deployed masterdata allows; collection expressions and arrays
/// convert to it. The default value is an empty list. JSON writes the array or the string <c>"Max"</c>.
/// </summary>
[JsonConverter(typeof(MaxOrConverterFactory))]
[CollectionBuilder(typeof(MaxList), nameof(MaxList.Create))]
public readonly struct MaxList<T> : IReadOnlyList<T>, IEquatable<MaxList<T>>
{
	private readonly T[]? items;
	private MaxList(bool isMax, T[]? items) { IsMax = isMax; this.items = items; }
	internal static MaxList<T> Of(ReadOnlySpan<T> items) => new(false, items.ToArray());

	public bool IsMax { get; }
	/// <summary>The explicit items. Throws for an unresolved <see cref="MaxOr.Max"/>.</summary>
	public IReadOnlyList<T> Items => IsMax ? throw new InvalidOperationException("The list is declared as Max and has not been resolved.") : items ?? Array.Empty<T>();
	public int Count => Items.Count;
	public T this[int index] => Items[index];
	public IEnumerator<T> GetEnumerator() => Items.GetEnumerator();
	System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

	public static implicit operator MaxList<T>(T[] items) => Of(items ?? throw new ArgumentNullException(nameof(items)));
	public static implicit operator MaxList<T>(MaxOr.Token _) => new(true, null);

	public bool Equals(MaxList<T> other) => IsMax == other.IsMax && (IsMax || Items.SequenceEqual(other.Items));
	public override bool Equals(object? obj) => obj is MaxList<T> other && Equals(other);
	public override int GetHashCode() => IsMax ? 1 : Items.Count;
	public static bool operator ==(MaxList<T> left, MaxList<T> right) => left.Equals(right);
	public static bool operator !=(MaxList<T> left, MaxList<T> right) => !left.Equals(right);
	public override string ToString() => IsMax ? MaxOr.Name : $"[{Items.Count}]";
}

public static class MaxList
{
	public static MaxList<T> Create<T>(ReadOnlySpan<T> items) => MaxList<T>.Of(items);
}
