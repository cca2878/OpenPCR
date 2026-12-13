using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Growth;
using OpenPCR.Host;

namespace OpenPCR.ServerImport;

/// <summary>One Grand Arena wave of <c>grand_arena/start</c>: its seed, the defenders and the IDs of the player's deck.</summary>
public sealed record GrandArenaWave(int WaveNumber, int Seed, BattleParty Defenders, int[] AttackerIds);

/// <summary>
/// The arena opponent of <c>arena/search</c> or <c>arena/info</c>: the scenario's OpponentTeamLevel and
/// OpponentEnhancements, and the defending party of its one duel.
/// </summary>
public sealed record ArenaOpponent(int TeamLevel, BattleParty Defenders, RawTeamEnhance? Enhancements = null);

/// <summary>The Grand Arena opponent of <c>grand_arena/start</c>.</summary>
public sealed record GrandArenaOpponent(int TeamLevel, RawTeamEnhance Enhancements, IReadOnlyList<GrandArenaWave> Waves);

/// <summary>Arena opponents from the search and start responses. The player's party is built from the account.</summary>
public static class ServerArena
{
	/// <summary>
	/// The selected opponent of <c>arena/search</c> or <c>arena/info</c> (<c>search_opponent</c>, by viewer ID), with the
	/// team enhancements of <c>arena/start</c> when given.
	/// </summary>
	public static ArenaOpponent Opponent(ServerResponse search, long viewerId, ServerResponse? start = null)
	{
		ArgumentNullException.ThrowIfNull(search);
		var opponents = search.Require("search_opponent");
		if (opponents.ValueKind != JsonValueKind.Array) throw new InvalidDataException("search_opponent must be an array.");
		var selected = opponents.EnumerateArray().Where(o => o.TryGetProperty("viewer_id", out var id) && id.GetInt64() == viewerId).ToArray();
		if (selected.Length != 1) throw new InvalidDataException($"search_opponent has {selected.Length} entries for viewer {viewerId}.");
		var deck = selected[0].GetProperty("arena_deck").Deserialize<WireUnit[]>(ServerResponse.Wire) ?? throw new InvalidDataException("Missing arena_deck.");
		return new ArenaOpponent(selected[0].GetProperty("team_level").GetInt32(), Defenders(deck), start is null ? null : Enhancements(start));
	}

	/// <summary>The seed of a single arena battle: the only <c>wave_info_list</c> entry of <c>arena/start</c>.</summary>
	public static int Seed(ServerResponse start)
	{
		ArgumentNullException.ThrowIfNull(start);
		var waves = start.Require<JsonElement[]>("wave_info_list");
		return waves.Length == 1 ? waves[0].GetProperty("seed").GetInt32() : throw new InvalidDataException("arena/start must have one wave.");
	}

	/// <summary>The opponent level, team enhancements and the waves of <c>grand_arena/start</c>, ordered by <c>wave_num</c>.</summary>
	public static GrandArenaOpponent GrandOpponent(ServerResponse start)
	{
		ArgumentNullException.ThrowIfNull(start);
		var waves = start.Require<JsonElement[]>("wave_info_list").Select(wave => new GrandArenaWave(wave.GetProperty("wave_num").GetInt32(), wave.GetProperty("seed").GetInt32(),
			Defenders(wave.GetProperty("vs_user_arena_deck").Deserialize<WireUnit[]>(ServerResponse.Wire) ?? throw new InvalidDataException("Missing vs_user_arena_deck.")),
			wave.TryGetProperty("user_arena_deck", out var own) && own.ValueKind == JsonValueKind.Array ? own.EnumerateArray().Select(u => u.GetProperty("id").GetInt32()).ToArray() : []))
			.OrderBy(wave => wave.WaveNumber).ToArray();
		if (waves.Select(w => w.WaveNumber).SequenceEqual(Enumerable.Range(1, waves.Length)) is false || waves.Length is < 2 or > 3)
			throw new InvalidDataException("grand_arena/start must have waves 1 to 2 or 3.");
		return new(start.Require("opponent_team_level").GetInt32(), Enhancements(start), waves);
	}

	internal static RawTeamEnhance Enhancements(ServerResponse start) =>
		BattlePlanner.Team(start.Optional<WirePrincessKnight>("versus_princess_knight_info"), start.Optional<WireUnitRole[]>("versus_unit_role_list") ?? []);

	/// <summary>Defenders keep their direct EX equipment and server bonus, as the arena deck gives them.</summary>
	private static BattleParty Defenders(WireUnit[] deck)
	{
		ArenaRequestValidation.CheckDeck(deck);
		return new BattleParty(deck.Select(BattleCharacter.FromUnit).ToArray());
	}
}
