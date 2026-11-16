using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace OpenPCR.PrefabExtractor;

internal sealed record BundleEntry(string Name, string Category, string PoolKey, string Md5, long Size);
internal sealed class Resources
{
	private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(60) };
	private readonly Dictionary<string, BundleEntry> entries = new(StringComparer.Ordinal);
	private readonly string cache;
	private readonly string? server;
	private int downloads;
	public IEnumerable<string> Names => entries.Keys.Order(StringComparer.Ordinal);
	/// <summary>The resource version the manifest records, or null for a manifest without version metadata.</summary>
	public string? Version { get; }
	/// <summary>Bundles fetched from the server by this instance.</summary>
	public int Downloads => downloads;
	/// <param name="server">HTTPS address of the resource server; null keeps every read inside <paramref name="cache"/>.</param>
	public Resources(string manifest, string cache, string? server)
	{
		if (server != null && (!Uri.TryCreate(server, UriKind.Absolute, out var uri) || uri.Scheme != "https")) throw new ArgumentException("The resource server must be an HTTPS address");
		this.cache = Path.GetFullPath(cache); this.server = server?.TrimEnd('/');
		using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = manifest, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
		connection.Open();
		using var command = connection.CreateCommand();
		command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='manifest_meta'";
		if (command.ExecuteScalar() != null) { command.CommandText = "SELECT ver FROM manifest_meta"; Version = command.ExecuteScalar() as string; }
		command.CommandText = "SELECT url,category,pool_key,md5,size FROM manifest_entries WHERE kind='asset' ORDER BY url";
		using var reader = command.ExecuteReader();
		while (reader.Read())
		{
			string url = reader.GetString(0);
			if (!url.StartsWith("a/", StringComparison.Ordinal)) continue;
			string name = url[2..];
			if (Path.GetFileName(name) != name || name.Contains('\\')) throw new InvalidDataException("Unsafe manifest bundle name: " + name);
			entries.Add(name, new BundleEntry(name, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt64(4)));
		}
		if (entries.Count == 0) throw new InvalidDataException("Manifest has no asset entries");
	}
	public bool Contains(string name) => entries.ContainsKey(name);
	public BundleEntry? Entry(string name) => entries.GetValueOrDefault(name);
	private static readonly System.Threading.AsyncLocal<SortedDictionary<string, BundleEntry>?> reads = new();
	/// <summary>Record every bundle <see cref="Fetch"/> returns in this asynchronous flow until disposed.</summary>
	public static ReadScope Track() => new();
	internal sealed class ReadScope : IDisposable
	{
		private readonly SortedDictionary<string, BundleEntry>? previous = reads.Value;
		public SortedDictionary<string, BundleEntry> Bundles { get; } = new(StringComparer.Ordinal);
		public ReadScope() => reads.Value = Bundles;
		public void Dispose() => reads.Value = previous;
	}
	public byte[] Fetch(string name)
	{
		if (!entries.TryGetValue(name, out var entry)) throw new FileNotFoundException("Bundle absent from manifest: " + name);
		reads.Value?.TryAdd(name, entry);
		string path = Path.Combine(cache, name);
		if (File.Exists(path))
		{
			byte[] cached = File.ReadAllBytes(path);
			if (Matches(entry, cached)) return cached;
			if (server == null) throw new InvalidDataException(name + ": the cached bundle differs from the manifest (size or MD5). Pass --server to download it again: " + path);
		}
		else if (server == null) throw new FileNotFoundException("Bundle is not in the cache: " + path + ". Pass --server to download it.");
		if (entry.PoolKey.Length < 2 || entry.PoolKey.Any(c => !Uri.IsHexDigit(c)) || entry.Category.Contains("..") || entry.Category.Contains('\\')) throw new InvalidDataException("Invalid manifest pool address");
		byte[] bytes;
		try { bytes = Network.Retry(() => Client.GetByteArrayAsync(server + "/pool/" + entry.Category + "/" + entry.PoolKey[..2] + "/" + entry.PoolKey)).GetAwaiter().GetResult(); }
		catch (Exception ex) when (ex is HttpRequestException or System.Threading.Tasks.TaskCanceledException) { throw new IOException(name + ": download failed: " + ex.Message, ex); }
		if (!Matches(entry, bytes)) throw new InvalidDataException(name + ": the downloaded bundle differs from the manifest (size or MD5)");
		Directory.CreateDirectory(cache);
		string temporary = path + "." + Guid.NewGuid().ToString("N") + ".part";
		try { File.WriteAllBytes(temporary, bytes); File.Move(temporary, path, true); }
		finally { if (File.Exists(temporary)) File.Delete(temporary); }
		System.Threading.Interlocked.Increment(ref downloads);
		return bytes;
	}
	private static bool Matches(BundleEntry entry, byte[] bytes)
		=> bytes.LongLength == entry.Size && Convert.ToHexStringLower(MD5.HashData(bytes)).Equals(entry.Md5, StringComparison.OrdinalIgnoreCase);
}

internal static class Network
{
	/// <summary>Three attempts for failures a repeat can cure: no response, a timeout, or a 5xx status.</summary>
	public static async System.Threading.Tasks.Task<T> Retry<T>(Func<System.Threading.Tasks.Task<T>> request)
	{
		for (int attempt = 1; ; attempt++)
		{
			try { return await request(); }
			catch (Exception ex) when (attempt < 3 && (ex is System.Threading.Tasks.TaskCanceledException || ex is HttpRequestException { StatusCode: null or >= System.Net.HttpStatusCode.InternalServerError }))
			{
				await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(attempt));
			}
		}
	}
}
