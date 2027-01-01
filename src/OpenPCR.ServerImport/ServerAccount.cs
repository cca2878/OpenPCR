using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Host;

namespace OpenPCR.ServerImport;

/// <summary>
/// The player's account from <c>load/index</c> and <c>home/index</c>: account-wide inputs and every owned character's growth.
/// Knight enhancement follows the account's quest progress. The clan-battle level rule uses the supplied server time.
/// </summary>
public sealed class ServerAccount
{
	/// <summary>Main story 2-6; its clear opens talent formation bonuses and talent weakness rates.</summary>
	internal const int KnightEnhanceQuestId = 11002006;

	/// <summary>Explicit Unix seconds or the load response timestamp, when supplied.</summary>
	public long? ServerTime { get; }
	/// <summary>Account-wide inputs with the complete read stories and EX inventory.</summary>
	public BattlePlayer Player { get; }
	/// <summary>Owned characters by ID, as in <c>unit_list</c>; server-computed parameters are not read.</summary>
	public IReadOnlyDictionary<int, BattleCharacter> Units { get; }

	private ServerAccount(long? serverTime, BattlePlayer player, IReadOnlyDictionary<int, BattleCharacter> units)
	{
		ServerTime = serverTime; Player = player; Units = units;
	}

	public static ServerAccount Read(ServerResponse loadIndex, ServerResponse homeIndex, long? serverTime = null)
	{
		ArgumentNullException.ThrowIfNull(loadIndex); ArgumentNullException.ThrowIfNull(homeIndex);
		long? now = serverTime ?? loadIndex.ServerTime;
		var input = new BattlePlayerInput(loadIndex.Require<WireUserInfo>("user_info"), loadIndex.Require<WireUnit[]>("unit_list"),
			loadIndex.Require<int[]>("read_story_ids"), loadIndex.Require<WireUnitRole[]>("unit_role_list"), loadIndex.Require<WireIniSetting>("ini_setting"),
			loadIndex.Require("errm").GetInt32(), Releases(loadIndex, homeIndex, now),
			loadIndex.Optional<WirePrincessKnight>("princess_knight_info"), loadIndex.Optional<WireExEquipment[]>("user_ex_equip") ?? []);
		input.Validate();
		var units = input.UnitList.ToDictionary(unit => unit.Id, unit => BattleCharacter.FromUnit(unit, includeBonus: false));
		var player = BattlePlayer.FromInput(input);
		player.Validate();
		return new(now, player, units);
	}

	/// <summary>The request reader also checks the team level required for knight enhancement.</summary>
	private static BattleReleases Releases(ServerResponse load, ServerResponse home, long? now)
	{
		var quests = home.Require("quest_list");
		if (quests.ValueKind != JsonValueKind.Array) throw new InvalidDataException("home/index quest_list must be an array.");
		bool knight = quests.EnumerateArray().Any(q => q.GetProperty("quest_id").GetInt32() == KnightEnhanceQuestId && q.GetProperty("clear_flg").GetInt32() > 0);
		return new(knight) { ConnectRankForClanBattle = CanApplyConnectRankToClanBattle(load, now) };
	}

	private static bool CanApplyConnectRankToClanBattle(ServerResponse load, long? now)
	{
		if (!load.Data.TryGetProperty("crcb", out var value)) return false;
		long release;
		try
		{
			// The server supplies Unix seconds. Apply the scalar conversions of JsonData.ToLong.
			release = value.ValueKind switch
			{
				JsonValueKind.Number when value.TryGetInt64(out long seconds) => seconds,
				JsonValueKind.Number => Convert.ToInt64(value.GetDouble()),
				JsonValueKind.String => Convert.ToInt64(value.GetString(), CultureInfo.InvariantCulture),
				JsonValueKind.False => 0,
				JsonValueKind.True => 1,
				_ => throw new InvalidDataException("Invalid load/index crcb timestamp.")
			};
		}
		catch (Exception error) when (error is FormatException or OverflowException)
		{
			throw new InvalidDataException("Invalid load/index crcb timestamp.", error);
		}
		if (release <= 0) return false;
		if (now is null) throw new InvalidDataException("Positive load/index crcb requires data_headers.servertime or an explicit serverTime.");
		return now >= release;
	}

	/// <summary>The account inputs with the EX inventory narrowed to the serials these characters equip.</summary>
	public BattlePlayer PlayerFor(IEnumerable<BattleCharacter> characters)
	{
		ArgumentNullException.ThrowIfNull(characters);
		var serials = characters.SelectMany(c => c.ExEquipment.Concat(c.ClanExEquipment)).Select(slot => slot.SerialId).Where(id => id != 0).ToHashSet();
		return Player with { ExInventory = Player.ExInventory.Where(item => serials.Contains(item.SerialId)).ToArray() };
	}

	/// <summary>The owned character, or an error naming it.</summary>
	public BattleCharacter Unit(int id) => Units.TryGetValue(id, out var unit) ? unit : throw new InvalidDataException("Character is not owned: " + id);
}
