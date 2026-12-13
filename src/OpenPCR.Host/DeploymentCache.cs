using System;
using System.Collections.Generic;

namespace OpenPCR.Host;

/// <summary>
/// Immutable values derived from one deployed read-only file, keyed by its path, size and write time.
/// Only the most recent file identity is retained; failed lookups are not cached.
/// </summary>
internal sealed class DeploymentCache<TKey, TValue> where TKey : notnull
{
	private readonly object gate = new();
	private (string Path, long Length, long Written) identity;
	private Dictionary<TKey, TValue> values = new();
	public TValue GetOrAdd((string Path, long Length, long Written) file, TKey key, Func<TKey, TValue> create)
	{
		lock (gate)
		{
			if (identity != file) { identity = file; values = new(); }
			if (!values.TryGetValue(key, out var value)) values.Add(key, value = create(key));
			return value;
		}
	}
	public bool TryGet((string Path, long Length, long Written) file, TKey key, out TValue value)
	{
		lock (gate)
		{
			if (identity == file && values.TryGetValue(key, out value!)) return true;
			value = default!;
			return false;
		}
	}
}
