using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenPCR.ServerImport;

/// <summary>
/// The <c>data</c> object of one game server response and the <c>data_headers.servertime</c> it was sent with. A file may hold
/// the response itself (<c>{"data_headers": …, "data": …}</c>), a recorded exchange whose <c>response</c> is such an object,
/// or the bare <c>data</c> object, which carries no server time.
/// </summary>
public sealed class ServerResponse
{
	public JsonElement Data { get; }
	/// <summary>Unix seconds from <c>data_headers.servertime</c>; null for a bare data object.</summary>
	public long? ServerTime { get; }

	private ServerResponse(JsonElement data, long? serverTime)
	{
		if (data.ValueKind != JsonValueKind.Object) throw new InvalidDataException("A server response data must be an object.");
		if (data.TryGetProperty("server_error", out var error)) throw new InvalidDataException("The server answered with an error: " + error.GetRawText());
		Data = data;
		ServerTime = serverTime;
	}

	public static ServerResponse Read(string path) => Parse(File.ReadAllText(path));
	public static ServerResponse Parse(string json)
	{
		using var document = JsonDocument.Parse(json);
		JsonInputValidation.RejectDuplicateProperties(document.RootElement);
		return From(document.RootElement);
	}

	/// <summary>Read a response from an element; the result holds its own copy.</summary>
	public static ServerResponse From(JsonElement element)
	{
		if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("A server response must be an object.");
		if (element.TryGetProperty("response", out var recorded) && recorded.ValueKind == JsonValueKind.Object && recorded.TryGetProperty("data", out _))
			element = recorded;
		if (element.TryGetProperty("data", out var data) && element.TryGetProperty("data_headers", out var headers))
		{
			long? time = headers.ValueKind == JsonValueKind.Object && headers.TryGetProperty("servertime", out var value) && value.ValueKind == JsonValueKind.Number
				? value.GetInt64() : null;
			return new(Lists(data), time);
		}
		return new(Lists(element), null);
	}

	/// <summary>
	/// The server encodes some lists as maps keyed 0..n-1 (seen: <c>arena/info</c> <c>search_opponent[].arena_deck</c>), and maps
	/// carry a nil key, recorded as <c>"null"</c>. Such a map becomes the list of its values in key order; other maps are kept.
	/// </summary>
	private static JsonElement Lists(JsonElement element)
	{
		var node = JsonNode.Parse(element.GetRawText());
		return JsonSerializer.SerializeToElement(Normalize(node));
	}

	/// <summary>A new tree; the source is only read, leaves are copied.</summary>
	private static JsonNode? Normalize(JsonNode? node)
	{
		switch (node)
		{
			case JsonObject obj:
				var keys = obj.Select(p => p.Key).Where(k => k != "null").ToArray();
				if (keys.Length > 0 && keys.Select((k, i) => k == i.ToString(System.Globalization.CultureInfo.InvariantCulture)).All(x => x))
					return new JsonArray(keys.Select(k => Normalize(obj[k])).ToArray());
				var copy = new JsonObject();
				foreach (var (key, value) in obj) copy[key] = Normalize(value);
				return copy;
			case JsonArray array:
				return new JsonArray(array.Select(Normalize).ToArray());
			default:
				return node?.DeepClone();
		}
	}

	internal JsonElement Require(string name) => Data.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
		? value : throw new InvalidDataException("The response has no " + name + ".");
	internal T Require<T>(string name) => Require(name).Deserialize<T>(Wire) ?? throw new InvalidDataException("The response has no " + name + ".");
	internal T? Optional<T>(string name) where T : class => Data.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
		? value.Deserialize<T>(Wire) : null;

	/// <summary>Server objects ignore fields OpenPCR does not read; required fields are declared on the wire records.</summary>
	internal static readonly JsonSerializerOptions Wire = new() { RespectNullableAnnotations = true };
}
