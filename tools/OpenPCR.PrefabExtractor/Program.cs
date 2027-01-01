using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace OpenPCR.PrefabExtractor;

internal static class Program
{
	public const string Usage = """
		OpenPCR.PrefabExtractor - builds and updates the databases of a resource deployment.

		  sync    --resources ROOT --version VERSION [--server HTTPS_URL] [--cache DIR] [--jobs N] [--rebuild]
		          [--with-masterdata [--rainbow FILE]]
		          Bring ROOT/prefab_VERSION.db to the resource version: create it when it is absent,
		          otherwise re-extract what changed since it was written and remove what the version no
		          longer has. --rebuild starts from an empty database.
		          --with-masterdata also prepares the master database from the same manifest.
		  masterdata --resources ROOT --version VERSION [--server HTTPS_URL] [--cache DIR]
		             [--rainbow FILE] [--rebuild]
		          Prepare only ROOT/masterdata_VERSION.db. Use the embedded CN Rainbow unless FILE is
		          specified. Keep an existing, usable master database unless --rebuild is given.
		  status  --resources ROOT --version VERSION [--with-masterdata]
		          Check the prefab database and optionally the master database. Exit 0 = usable.

		--server is the address of the resource server. Nothing is downloaded without it and no server
		is preset. The manifest of VERSION and the bundles a run reads are kept under --cache (default
		ROOT/cache) and checked against the manifest's size and MD5, so a sync without --server works
		when the cache already holds them. The cache may be deleted after a sync; the next one fetches
		only what changed. A failed run leaves the existing database untouched.
		Exit codes: 0 = done, 1 = failed, 2 = the command line is not valid.

		Maintenance:
		  sync or masterdata ... [--manifest FILE] [--bundles DIR]
		          --manifest names an existing manifest database instead of --version. --bundles selects
		          a bundle directory instead of CACHE/bundles.
		  sync    ... --source SOURCE ...
		          Limit the sync to the named prefab sources. Cannot be combined with --with-masterdata.
		  extract --resources ROOT (--version VERSION | --manifest FILE) --source SOURCE ... [--keys KEY ...]
		          [--server HTTPS_URL] [--cache DIR] [--bundles DIR] [--jobs N]
		          Extract the named sources again, or the given keys of one source, whether or not
		          their bundles changed.
		  compare REFERENCE CANDIDATE
		          Compare two prefab databases by content. Exit 0 = identical.
		  sources
		          List the sources and the tables each one writes.
		""";

	public static async Task<int> Main(string[] args)
	{
		try
		{
			if (args.Length == 0) { Console.Error.WriteLine(Usage); return 2; }
			if (args.Any(a => a is "--help" or "-h") || args[0] == "help") { Console.WriteLine(Usage); return 0; }
			switch (args[0])
			{
				case "sync" or "extract" or "masterdata": return await Deploy(Request.Parse(args));
				case "status":
					var status = new Arguments(args.Skip(1), ["--resources", "--version"], [], ["--with-masterdata"], 0);
					string version = status.Required("--version");
					if (version.Length == 0 || !version.All(char.IsAsciiDigit)) throw new UsageException("--version must contain digits only");
					string root = status.Required("--resources");
					if (status.Flag("--with-masterdata"))
					{
						RequireMasterVersion(version);
						string master = MasterData.DatabasePath(root, version);
						MasterData.Validate(master);
						Console.WriteLine("Masterdata:       " + master);
					}
					return Status(root, version);
				case "compare":
					var compare = new Arguments(args.Skip(1), [], [], [], 2);
					return DatabaseComparison.Compare(compare.Positional[1], compare.Positional[0]);
				case "sources":
					_ = new Arguments(args.Skip(1), [], [], [], 0);
					foreach (var (source, tables) in Table.Sources) Console.WriteLine(source + ": " + string.Join(", ", tables.Select(t => t.Name)));
					return 0;
				default: throw new UsageException("Unknown command: " + args[0]);
			}
		}
		catch (UsageException ex) { Console.Error.WriteLine(ex.Message + "\nRun OpenPCR.PrefabExtractor --help for the commands and their options."); return 2; }
		catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
	}

	/// <summary>The versioned prefab database of a resource root, at the path the host opens.</summary>
	internal static string DatabasePath(string root, string version) => Path.Combine(Path.GetFullPath(root), "prefab_" + version + ".db");

	internal static void RequireMasterVersion(string version)
	{
		if (!MasterData.IsVersion(version))
			throw new UsageException("Masterdata requires a twelve-digit resource version");
	}

	private static bool ReuseMaster(string output, Request request)
	{
		if (request.Rebuild || !File.Exists(output)) return false;
		MasterData.Validate(output);
		Console.WriteLine("Keeping existing masterdata: " + output + ". Use --rebuild to replace it.");
		return true;
	}

	private static async Task<int> Deploy(Request request)
	{
		var rainbow = request.WithMasterData ? Rainbow.Load(request.RainbowPath) : null;
		if (request.Command == "masterdata" && request.Version != null &&
			ReuseMaster(MasterData.DatabasePath(request.Root, request.Version), request)) return 0;
		string cache = Path.GetFullPath(request.Cache ?? Path.Combine(request.Root, "cache"));
		string manifest = request.Manifest ?? Path.Combine(cache, "manifest_" + request.Version + ".db");
		if (!File.Exists(manifest))
		{
			if (request.Manifest != null) throw new FileNotFoundException("Manifest not found: " + manifest);
			if (request.Server == null) throw new FileNotFoundException("No manifest of version " + request.Version + " in " + cache + ". Pass --server to download it.");
			try { await ManifestBuilder.Build(request.Version!, manifest, request.Server); }
			catch (System.Net.Http.HttpRequestException ex)
			{
				throw new IOException(ex.StatusCode == System.Net.HttpStatusCode.NotFound
					? "The server has no manifest of resource version " + request.Version + " (HTTP 404). Check --version and --server."
					: "Cannot download the manifest of resource version " + request.Version + ": " + ex.Message, ex);
			}
			catch (TaskCanceledException ex) { throw new IOException("Cannot download the manifest of resource version " + request.Version + ": the server did not answer in time.", ex); }
		}
		var resources = new Resources(manifest, request.Bundles ?? Path.Combine(cache, "bundles"), request.Server);
		string targetVersion = request.Version ?? resources.Version ?? throw new InvalidDataException("The manifest does not record its resource version: " + manifest);
		if (targetVersion.Length == 0 || !targetVersion.All(char.IsAsciiDigit)) throw new InvalidDataException("The manifest resource version must contain digits only: " + targetVersion);
		if (request.WithMasterData && (resources.Version != targetVersion || !MasterData.IsVersion(targetVersion)))
			throw new InvalidDataException("Masterdata requires a manifest recording the requested version: " + manifest);
		string prefab = DatabasePath(request.Root, targetVersion);
		string master = MasterData.DatabasePath(request.Root, targetVersion);
		Directory.CreateDirectory(Path.GetDirectoryName(prefab)!);
		string suffix = "." + Guid.NewGuid().ToString("N") + ".part";
		string prefabPart = prefab + suffix;
		string? masterPart = null;
		try
		{
			if (rainbow != null && !ReuseMaster(master, request))
			{
				masterPart = master + suffix;
				MasterData.Extract(resources, masterPart, rainbow);
			}
			string? summary = request.Command == "masterdata" ? null : await StagePrefab(request, resources, prefab, prefabPart);
			void PublishPrefab()
			{
				if (summary != null) File.Move(prefabPart, prefab, true);
			}
			if (masterPart == null) PublishPrefab();
			else
			{
				PublishMaster(masterPart, master, request.Rebuild, PublishPrefab);
				Console.WriteLine("Saved " + master);
			}
			if (summary != null) Console.WriteLine("Saved " + prefab + ": " + summary);
			return 0;
		}
		finally
		{
			if (masterPart != null) File.Delete(masterPart);
			File.Delete(prefabPart);
		}
	}

	// Both candidates have passed validation. Restore the previous master if publishing the prefab fails.
	internal static void PublishMaster(string part, string output, bool rebuild, Action publishPrefab)
	{
		MasterData.CheckSidecars(output);
		string? backup = rebuild && File.Exists(output) ? part + ".backup" : null;
		if (backup != null) File.Replace(part, output, backup);
		else File.Move(part, output);
		try { publishPrefab(); }
		catch
		{
			if (backup != null) File.Move(backup, output, true);
			else File.Delete(output);
			throw;
		}
		if (backup != null) File.Delete(backup);
	}

	private static async Task<string?> StagePrefab(Request request, Resources resources, string output, string temporary)
	{
		bool sync = request.Command == "sync", complete = sync && request.Sources.Count == 0;
		if (complete && resources.Version == null) throw new InvalidDataException("The manifest does not record its resource version");
		bool existing = !request.Rebuild && File.Exists(output) && new FileInfo(output).Length != 0;
		Console.WriteLine((existing ? "Updating " : "Creating ") + output + (resources.Version == null ? "" : " from resource version " + resources.Version));
		if (existing)
		{
			using var original = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = output, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
			using var staging = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporary, Pooling = false }.ToString());
			original.Open(); staging.Open(); original.BackupDatabase(staging);
		}
		int extracted = 0, removed = 0; bool changed, upgraded;
		using (var database = new Database(temporary))
		{
			foreach (string source in Sources.Names.Where(name => complete || request.Sources.Contains(name)))
			{
				var keys = request.Keys.Count != 0 ? request.Keys : Sources.Keys(source, resources, database).ToList();
				if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Count) throw new ArgumentException(source + ": duplicate keys");
				if (!sync)
				{
					if (keys.Count == 0) throw new InvalidDataException(source + ": the manifest has no keys for this source");
					Console.WriteLine(source + ": " + keys.Count + " keys");
				}
				else
				{
					var plan = database.PlanUpdate(source, keys, resources);
					foreach (string key in plan.Removed) database.Write(source, key, new Rows(source));
					Console.WriteLine(source + ": " + plan.Changed.Count + " to extract, " + plan.Removed.Count + " removed, " + (keys.Count - plan.Changed.Count) + " unchanged");
					removed += plan.Removed.Count; keys = plan.Changed;
				}
				if (keys.Count == 0) continue;
				await Extract(source, keys, resources, database, request.Jobs); extracted += keys.Count;
			}
			if (!existing || database.Upgraded || extracted != 0 || removed != 0) database.Derive();
			if (complete) database.RequireComplete();
			// A complete sync records its version; any other run keeps the record only while it still describes the content.
			string? recorded = database.Meta(Database.ResourceVersion), version = complete || recorded == resources.Version ? resources.Version : null;
			if (recorded != version) database.SetMeta(Database.ResourceVersion, version);
			changed = !existing || database.Upgraded || extracted != 0 || removed != 0 || recorded != version;
			if (changed) database.Commit();
			upgraded = database.Upgraded;
		}
		// The retired schema 11 tables leave free pages behind.
		if (upgraded)
		{
			using var compact = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporary, Pooling = false }.ToString());
			compact.Open(); using var vacuum = compact.CreateCommand(); vacuum.CommandText = "VACUUM"; vacuum.ExecuteNonQuery();
		}
		if (!changed) { Console.WriteLine("Already up to date: " + output); return null; }
		return extracted + " scopes extracted, " + removed + " removed, " + resources.Downloads + " bundles downloaded";
	}

	private static int Status(string root, string version)
	{
		string path = DatabasePath(root, version);
		if (!File.Exists(path) || new FileInfo(path).Length == 0) { Console.Error.WriteLine("No prefab database at " + path + ". Create it with sync."); return 1; }
		using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
		connection.Open();
		List<(string, long)> Query(string sql)
		{
			using var command = connection.CreateCommand(); command.CommandText = sql; using var reader = command.ExecuteReader();
			var rows = new List<(string, long)>(); while (reader.Read()) rows.Add((reader.GetString(0), reader.FieldCount > 1 ? reader.GetInt64(1) : 0));
			return rows;
		}
		bool Has(string table) => Query("SELECT name FROM sqlite_master WHERE type='table' AND name='" + table + "'").Count != 0;
		if (!Has("prefab_meta")) { Console.Error.WriteLine("Not a prefab database: " + path); return 1; }
		var meta = new Dictionary<string, string>(StringComparer.Ordinal);
		using (var command = connection.CreateCommand())
		{
			command.CommandText = "SELECT key,value FROM prefab_meta"; using var reader = command.ExecuteReader();
			while (reader.Read()) meta[reader.GetString(0)] = reader.GetString(1);
		}
		string schema = meta.GetValueOrDefault("schema_version", "missing"), unity = meta.GetValueOrDefault("unity_version", "missing");
		string? recorded = meta.GetValueOrDefault(Database.ResourceVersion);
		Console.WriteLine("Database:         " + path + " (" + (new FileInfo(path).Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB)");
		Console.WriteLine("Schema:           " + schema);
		Console.WriteLine("Unity version:    " + unity);
		Console.WriteLine("Resource version: " + (recorded ?? "not recorded"));
		if (Has("source_bundle"))
		{
			var counts = Query("SELECT source,COUNT(DISTINCT scope_key) FROM source_bundle GROUP BY source").ToDictionary(row => row.Item1, row => row.Item2, StringComparer.Ordinal);
			foreach (string source in Sources.Names) Console.WriteLine(("  " + source).PadRight(18) + counts.GetValueOrDefault(source) + " keys");
		}
		if (schema == Database.SchemaVersion && Has("effect") && Database.OutdatedEffectBundles(connection).Count != 0)
		{
			Console.Error.WriteLine("Skill effect component data is outdated. Run sync to refresh skill_effect bundles.");
			return 1;
		}
		if (schema == Database.SchemaVersion && unity == UnitPrefabBuilder.UnityVersion && recorded == version) { Console.WriteLine("Usable by this build."); return 0; }
		if (schema == Database.SchemaVersion && unity == UnitPrefabBuilder.UnityVersion && recorded != version)
		{
			Console.Error.WriteLine("Not usable for resource version " + version + "; recorded resource_version is " + (recorded ?? "missing") + ". Run sync for version " + version + ".");
			return 1;
		}
		Console.Error.WriteLine("Not usable by this build, which reads schema " + Database.SchemaVersion + " for Unity " + UnitPrefabBuilder.UnityVersion + ". " +
			(Database.Upgradable(schema) && unity == UnitPrefabBuilder.UnityVersion ? "Run sync to upgrade it." : "Run sync with --rebuild."));
		return 1;
	}

	/// <summary>
	/// At most <paramref name="jobs"/> parses run at once inside a window of <paramref name="jobs"/> * 4 started keys. The
	/// writer consumes results in key order as each becomes ready, so a slow key does not idle the other workers and writes
	/// overlap parsing. Each worker owns its AssetsManager; key-order writes keep shared projectile identities stable.
	/// </summary>
	private static async Task Extract(string source, List<string> keys, Resources resources, Database database, int jobs)
	{
		using var slots = new System.Threading.SemaphoreSlim(jobs);
		var pending = new Task<Rows>[keys.Count];
		Task<Rows> Start(string key) => Task.Run(async () =>
		{
			await slots.WaitAsync();
			try
			{
				using var reads = Resources.Track();
				var rows = Sources.Parse(source, key, resources);
				if (reads.Bundles.Count == 0) throw new InvalidDataException("No manifest bundle was read");
				rows.Bundles.AddRange(reads.Bundles.Values);
				rows.Pack(source);
				return rows;
			}
			catch (Exception ex) { throw new InvalidDataException(source + "/" + key + ": " + ex.Message, ex); }
			finally { slots.Release(); }
		});
		int started = 0;
		for (; started < Math.Min(jobs * 4, keys.Count); started++) pending[started] = Start(keys[started]);
		for (int i = 0; i < keys.Count; i++)
		{
			var rows = await pending[i]; pending[i] = null!;
			if (started < keys.Count) { pending[started] = Start(keys[started]); started++; }
			database.Write(source, keys[i], rows);
			int done = i + 1;
			if (done % (jobs * 25) == 0 || done == keys.Count) Console.WriteLine("  " + done + "/" + keys.Count);
		}
	}
}

/// <summary>A command line the tool cannot act on; reported with a pointer to --help and exit code 2.</summary>
internal sealed class UsageException(string message) : ArgumentException(message);

/// <summary>Options of one command: single values, lists (one or more values per occurrence), flags and positionals.</summary>
internal sealed class Arguments
{
	private readonly Dictionary<string, List<string>> values = new(StringComparer.Ordinal);
	public List<string> Positional { get; } = new();
	public Arguments(IEnumerable<string> args, string[] single, string[] lists, string[] flags, int positional)
	{
		string[] input = args.ToArray();
		for (int i = 0; i < input.Length; i++)
		{
			string name = input[i];
			bool Next() => i + 1 < input.Length && !input[i + 1].StartsWith("--", StringComparison.Ordinal);
			if (!name.StartsWith("--", StringComparison.Ordinal)) { Positional.Add(name); continue; }
			if (flags.Contains(name)) { if (!values.TryAdd(name, [])) throw new UsageException("Repeated option: " + name); continue; }
			if (single.Contains(name))
			{
				if (!Next()) throw new UsageException("Missing value for " + name);
				if (!values.TryAdd(name, [input[++i]])) throw new UsageException("Repeated option: " + name);
				continue;
			}
			if (!lists.Contains(name)) throw new UsageException("Unknown option: " + name);
			if (!Next()) throw new UsageException("Missing value for " + name);
			if (!values.TryGetValue(name, out var list)) values[name] = list = new();
			while (Next()) list.Add(input[++i]);
		}
		if (Positional.Count != positional) throw new UsageException(positional == 0 ? "Unexpected argument: " + Positional[0] : "Expected " + positional + " file arguments");
	}
	public bool Flag(string name) => values.ContainsKey(name);
	public string? Value(string name) => values.TryGetValue(name, out var list) ? list[0] : null;
	public string Required(string name) => Value(name) ?? throw new UsageException("Required option: " + name);
	public List<string> List(string name) => values.TryGetValue(name, out var list) ? list : new();
}

/// <summary>A validated resource preparation command.</summary>
internal sealed record Request(string Command, string Root, string? Version, string? Manifest, string? Server, string? Cache, string? Bundles, int Jobs, bool Rebuild, List<string> Sources, List<string> Keys, bool WithMasterData, string? RainbowPath)
{
	public static Request Parse(string[] args)
	{
		bool sync = args[0] == "sync", masterOnly = args[0] == "masterdata";
		var a = new Arguments(args.Skip(1),
			["--resources", "--version", "--manifest", "--server", "--cache", "--bundles", "--jobs", "--rainbow"],
			masterOnly ? [] : sync ? ["--source"] : ["--source", "--keys"],
			sync ? ["--rebuild", "--with-masterdata"] : masterOnly ? ["--rebuild"] : [], 0);
		bool withMaster = masterOnly || a.Flag("--with-masterdata");
		if (masterOnly && a.Value("--jobs") != null) throw new UsageException("--jobs applies only to prefab extraction");
		if (!withMaster && a.Value("--rainbow") != null) throw new UsageException("--rainbow requires masterdata or sync --with-masterdata");
		if (withMaster && a.List("--source").Count != 0) throw new UsageException("--with-masterdata requires a full sync");
		string? version = a.Value("--version"), manifest = a.Value("--manifest"), server = a.Value("--server");
		if ((version == null) == (manifest == null)) throw new UsageException("Give the resource version with --version, or an existing manifest database with --manifest");
		if (version != null && (version.Length == 0 || !version.All(char.IsAsciiDigit))) throw new UsageException("--version must contain digits only");
		if (withMaster && version != null) Program.RequireMasterVersion(version);
		if (server != null && (!Uri.TryCreate(server, UriKind.Absolute, out var uri) || uri.Scheme != "https")) throw new UsageException("--server must be an HTTPS address");
		int jobs = Math.Min(Environment.ProcessorCount, 8);
		if (a.Value("--jobs") is { } text && (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out jobs) || jobs is < 1 or > 64)) throw new UsageException("--jobs must be in 1..64");
		var sources = a.List("--source"); var keys = a.List("--keys");
		if (sources.FirstOrDefault(s => !Table.Sources.ContainsKey(s)) is { } unknown) throw new UsageException("Unknown source: " + unknown + ". The sources command lists them.");
		if (sources.Distinct(StringComparer.Ordinal).Count() != sources.Count) throw new UsageException("Repeated source");
		if (args[0] == "extract" && sources.Count == 0) throw new UsageException("extract needs at least one --source");
		if (keys.Count != 0 && sources.Count != 1) throw new UsageException("--keys needs exactly one --source");
		if (a.Flag("--rebuild") && sources.Count != 0) throw new UsageException("--rebuild rebuilds every source and cannot be combined with --source");
		return new(args[0], a.Required("--resources"), version, manifest, server?.TrimEnd('/'), a.Value("--cache"), a.Value("--bundles"), jobs, a.Flag("--rebuild"), sources, keys, withMaster, a.Value("--rainbow"));
	}
}
