using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Host;

namespace OpenPCR.ServerImport;

/// <summary>
/// The player's account from <c>load/index</c> and <c>home/index</c>: account-wide inputs and every owned character's growth.
/// Release switches are judged at the given server time, by default the <c>load/index</c> response's.
/// </summary>
public sealed class ServerAccount
{
	/// <summary>Main story 2-6; its clear opens talent formation bonuses and talent weakness rates.</summary>
	internal const int KnightEnhanceQuestId = 11002006;

	/// <summary>Unix seconds at which the release switches were judged.</summary>
	public long ServerTime { get; }
	/// <summary>Account-wide inputs with the complete read stories and EX inventory.</summary>
	public BattlePlayer Player { get; }
	/// <summary>Owned characters by ID, as in <c>unit_list</c>; server-computed parameters are not read.</summary>
	public IReadOnlyDictionary<int, BattleCharacter> Units { get; }

	private ServerAccount(long serverTime, BattlePlayer player, IReadOnlyDictionary<int, BattleCharacter> units)
	{
		ServerTime = serverTime; Player = player; Units = units;
	}

	public static ServerAccount Read(ServerResponse loadIndex, ServerResponse homeIndex, long? serverTime = null)
	{
		ArgumentNullException.ThrowIfNull(loadIndex); ArgumentNullException.ThrowIfNull(homeIndex);
		long now = serverTime ?? loadIndex.ServerTime ?? throw new InvalidDataException("load/index has no data_headers.servertime; give the server time explicitly.");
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

	/// <summary>
	/// A release is open once its <c>load/index</c> time has passed; KnightEnhance follows the clear of main story 2-6 in
	/// <c>home/index</c>. The level requirement of KnightEnhance is checked when the request is read.
	/// </summary>
	internal static BattleReleases Releases(ServerResponse load, ServerResponse home, long now)
	{
		bool Released(string key)
		{
			if (!load.Data.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null) return false;
			long at = value.GetInt64();
			return at >= 1 && now >= at;
		}
		var quests = home.Require("quest_list");
		if (quests.ValueKind != JsonValueKind.Array) throw new InvalidDataException("home/index quest_list must be an array.");
		bool knight = quests.EnumerateArray().Any(q => q.GetProperty("quest_id").GetInt32() == KnightEnhanceQuestId && q.GetProperty("clear_flg").GetInt32() > 0);
		return new(Released("chr"), Released("cbslf"), Released("sdlb"), knight);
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
