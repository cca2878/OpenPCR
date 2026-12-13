using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Host;
using OpenPCR.ServerImport;

/// <summary>A command line the Runner cannot act on, as opposed to a request it rejects; exit code 2.</summary>
internal sealed class UsageException(string message) : ArgumentException(message);

/// <summary>--option value pairs; every option is used once and all must be consumed.</summary>
internal sealed class Options
{
	private readonly Dictionary<string, string> values = new(StringComparer.Ordinal);
	internal Options(string[] args)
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
	internal int? Integer(string key) => Take(key) is not { } value ? null
		: int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : throw new UsageException("--" + key + " takes a whole number: " + value);
	internal long? Long(string key) => Take(key) is not { } value ? null
		: long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) ? number : throw new UsageException("--" + key + " takes a whole number: " + value);
	internal int[]? Integers(string key) => Take(key)?.Split(',', StringSplitOptions.TrimEntries).Select(value =>
		int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : throw new UsageException("--" + key + " takes comma-separated IDs: " + value)).ToArray();
	internal void Complete()
	{
		if (values.Count > 0) throw new UsageException("Unknown or inapplicable option: " + string.Join(", ", values.Keys));
	}
}

/// <summary>validate, resolve and import: request checks, concrete requests and request parts, without running a battle.</summary>
internal static class RequestCommands
{
	internal static readonly string[] ImportKinds = ["account", "labyrinth", "seeds", "arena", "grand-arena", "support"];

	/// <summary>Whether a request is v3 (true) or v2 (false), by its root Schema; any other schema is rejected.</summary>
	internal static bool IsV3(JsonElement root)
	{
		if (BattleDocument.Declares(root)) return true;
		string? schema = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Schema", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
		return schema == BattleRequest.CurrentSchema ? false : throw new InvalidDataException("Unsupported battle request schema: " + (schema ?? "(none)"));
	}

	/// <summary>Read a v3 document against the resources, or a v2 request, as an explicit v3 document.</summary>
	internal static BattleDocument ReadRequest(string path, string resources)
	{
		string text = File.ReadAllText(path);
		using var json = JsonDocument.Parse(text);
		return IsV3(json.RootElement) ? BattleDocument.Parse(text, resources) : BattleRequest.Parse(text).Upgrade();
	}

	/// <summary>
	/// Prepare every battle that can be prepared before running: each arena wave, otherwise the first battle (for EX, the
	/// party of the start state). Later EX parties start from the previous party's result. Findings list growth outside the
	/// game's limits; they do not make the request invalid.
	/// </summary>
	internal static object Validate(Options options)
	{
		string resources = options.Require("resources"), path = options.Require("request");
		options.Complete();
		var document = ReadRequest(path, resources);
		var simulator = new BattleSimulator(resources, document.MasterVersion);
		var scenario = simulator.Import(document);
		object[] prepared = scenario switch
		{
			ArenaRequest arena => [Wave(simulator.Prepare(arena, 0))],
			GrandArenaRequest grand => Enumerable.Range(0, grand.Battles.Length).Select(index => (object)Wave(simulator.Prepare(grand, index))).ToArray(),
			_ => [Battle(simulator.Prepare(scenario))]
		};
		return new { Valid = true, document.MasterVersion, Mode = BattleDocument.ModeOf(scenario), Prepared = prepared, Findings = simulator.Check(scenario) };
	}

	/// <summary>The request as an explicit v3 document: its declarations expanded with the request's resource version.</summary>
	internal static BattleDocument Resolve(Options options)
	{
		string resources = options.Require("resources"), path = options.Require("request");
		options.Complete();
		return ReadRequest(path, resources);
	}

	private static object Wave(PreparedArenaBattle wave) => new { wave.WaveNumber, wave.SystemId, Attackers = wave.Attackers.Count, Defenders = wave.Defenders.Count };
	private static object Battle(PreparedBattle battle)
	{
		var definition = battle.Inputs.Definition;
		return new { definition.Scene.Category, definition.Party, Enemies = definition.Scene.EnemyIds };
	}

	/// <summary>
	/// Server responses to a v3 request part; parties, openings and settings are the caller's. Every option is read and
	/// checked before any file is opened, so a malformed command line is reported as such.
	/// </summary>
	internal static object Import(string kind, Options options)
	{
		Func<object> run = kind switch
		{
			"account" => Account(options),
			"labyrinth" => Labyrinth(options),
			"seeds" => Seeds(options),
			"arena" => Arena(options),
			"grand-arena" => GrandArena(options),
			"support" => Support(options),
			_ => throw new UsageException("Unknown import kind: " + kind + ". Kinds: " + string.Join(", ", ImportKinds) + ".")
		};
		options.Complete();
		return run();
	}

	private static Func<ServerAccount> AccountReader(Options options)
	{
		string load = options.Require("load"), home = options.Require("home");
		long? time = options.Long("server-time");
		return () => ServerAccount.Read(ServerResponse.Read(load), ServerResponse.Read(home), time);
	}

	private static Func<object> Account(Options options)
	{
		var read = AccountReader(options);
		int[]? ids = options.Integers("units");
		return () =>
		{
			var account = read();
			if (ids is null) return new { account.ServerTime, account.Player, Units = account.Units.Values.ToArray() };
			var units = ids.Select(account.Unit).ToArray();
			return new { account.ServerTime, Player = account.PlayerFor(units), Units = units };
		};
	}

	private static Func<object> Labyrinth(Options options)
	{
		var read = AccountReader(options);
		string top = options.Require("top"), resume = options.Require("resume");
		int? quest = options.Integer("quest-id");
		return () =>
		{
			var account = read();
			var context = ServerLabyrinth.Context(account, ServerResponse.Read(top), ServerResponse.Read(resume), quest);
			return new { account.ServerTime, Player = ServerLabyrinth.Player(account, context), Labyrinth = context };
		};
	}

	private static Func<object> Seeds(Options options)
	{
		string? normal = options.Take("battle-start"), ex = options.Take("boss-battle-start");
		if ((normal is null) == (ex is null)) throw new UsageException("Give one of --battle-start or --boss-battle-start.");
		return normal is not null
			? () => new { Seeds = new[] { ServerLabyrinth.Seed(ServerResponse.Read(normal)) } }
			: () => new { Seeds = ServerLabyrinth.ExSeeds(ServerResponse.Read(ex!)) };
	}

	private static Func<object> Arena(Options options)
	{
		string search = options.Require("search");
		long viewer = options.Long("viewer-id") ?? throw new UsageException("Required: --viewer-id");
		string? start = options.Take("start");
		return () =>
		{
			var started = start is null ? null : ServerResponse.Read(start);
			var opponent = ServerArena.Opponent(ServerResponse.Read(search), viewer, started);
			return started is null ? new { Opponent = opponent } : new { Opponent = opponent, Seed = ServerArena.Seed(started) };
		};
	}

	private static Func<object> GrandArena(Options options)
	{
		string start = options.Require("start");
		return () => ServerArena.GrandOpponent(ServerResponse.Read(start));
	}

	private static Func<object> Support(Options options)
	{
		string list = options.Require("list");
		int unit = options.Integer("unit-id") ?? throw new UsageException("Required: --unit-id");
		long? owner = options.Long("owner-viewer-id");
		return () => new { Support = ServerTrial.Support(ServerResponse.Read(list), unit, owner) };
	}
}
