using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OpenPCR.BattleEditor;

/// <summary>A command line the tool cannot act on, as opposed to a request or edit it rejects; exit code 2.</summary>
internal sealed class UsageException(string message) : ArgumentException(message);

internal sealed class Arguments
{
	private readonly Dictionary<string, string> values = new(StringComparer.Ordinal);
	internal Arguments(string[] args)
	{
		for (int i = 0; i < args.Length; i += 2)
		{
			if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 == args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
				throw new UsageException("Expected --option value: " + args[i]);
			if (!values.TryAdd(args[i], args[i + 1])) throw new UsageException("Repeated option: " + args[i]);
		}
	}
	internal string? Take(string key) => values.Remove("--" + key, out var value) ? value : null;
	internal string Require(string key) => Take(key) ?? throw new UsageException("Required: --" + key);
	internal void RequirePresent(params string[] keys)
	{
		foreach (string key in keys) if (!values.ContainsKey("--" + key)) throw new UsageException("Required: --" + key);
	}
	internal int? Integer(string key) => Take(key) is not { } value ? null : int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : throw new UsageException("--" + key + " takes a whole number: " + value);
	internal long? Long(string key) => Take(key) is not { } value ? null : long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) ? number : throw new UsageException("--" + key + " takes a whole number: " + value);
	internal float? Single(string key) => Take(key) is not { } value ? null : float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : throw new UsageException("--" + key + " takes a number: " + value);
	internal bool? Boolean(string key) => Take(key) is not { } value ? null : bool.TryParse(value, out bool flag) ? flag : throw new UsageException("--" + key + " takes true or false: " + value);
	internal void Complete()
	{
		if (values.Count > 0) throw new UsageException("Unknown or inapplicable option: " + string.Join(", ", values.Keys));
	}
	internal static int Positive(int value, string name)
	{
		if (value <= 0) throw new InvalidDataException(name + " must be positive.");
		return value;
	}
}
