using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace OpenPCR.Host;

/// <summary>
/// Battle request <c>openpcr-battle/v2</c>: the player side, device settings, the battle sequence and exactly one mode
/// section. Server-shaped objects ignore undeclared fields; OpenPCR-defined objects reject unknown fields.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BattleRequest(
	[property: JsonRequired] string Schema,
	[property: JsonRequired] string MasterVersion,
	[property: JsonRequired] BattlePlayerInput Player,
	[property: JsonRequired] BattleDeviceSettings Settings,
	[property: JsonRequired] BattleEntryInput[] Battles,
	ClanBattleInput? ClanBattle = null,
	LabyrinthInput? Labyrinth = null)
{
	public const string CurrentSchema = "openpcr-battle/v2";
	public ArenaInput? Arena { get; init; }
	public ArenaInput? GrandArena { get; init; }
	internal bool IsArena => Arena is not null || GrandArena is not null;
	public static BattleRequest Read(string path) => Parse(File.ReadAllText(path));
	public static BattleRequest Parse(string json)
	{
		using var document = JsonDocument.Parse(json);
		JsonInputValidation.RejectDuplicateProperties(document.RootElement);
		var result = document.RootElement.Deserialize<BattleRequest>(JsonOptions()) ?? throw new InvalidDataException("Battle request is null.");
		result.Validate();
		return result;
	}
	public string ToJson() { Validate(); return JsonSerializer.Serialize(this, JsonOptions()); }
	/// <summary>One shared instance: the serializer builds its converters per options object, and locks it on first use.</summary>
	internal static JsonSerializerOptions JsonOptions() => jsonOptions;
	private static readonly JsonSerializerOptions jsonOptions = new()
	{
		WriteIndented = true,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		Converters = { new JsonStringEnumConverter() }
	};
	/// <summary>Structural checks that need no resources; masterdata-dependent checks run while planning.</summary>
	internal void Validate() => ToScenario();

	/// <summary>The same request as an <c>openpcr-battle/v3</c> document.</summary>
	public BattleDocument Upgrade() => BattleDocument.Create(MasterVersion, ToScenario());

	/// <summary>Read the versioned document as a library scenario. Checks duplicated source identities during import.</summary>
	internal BattleScenario ToScenario()
	{
		if (Schema != CurrentSchema) throw new InvalidDataException("Unsupported battle request schema: " + Schema);
		if (Battles is null || Battles.Any(b => b is null)) throw new InvalidDataException("Battles are required.");
		if ((ClanBattle is null ? 0 : 1) + (Labyrinth is null ? 0 : 1) + (Arena is null ? 0 : 1) + (GrandArena is null ? 0 : 1) != 1)
			throw new InvalidDataException("Exactly one mode section (ClanBattle, Labyrinth, Arena or GrandArena) is required.");
		if (!ResourceDatabases.IsMasterVersion(MasterVersion)) throw new InvalidDataException("MasterVersion must be twelve digits.");
		if (Player is null || Settings is null) throw new InvalidDataException("Player and Settings are required.");
		Player.Validate();
		var player = BattlePlayer.FromInput(Player);
		var owned = Player.UnitList.ToDictionary(u => u.Id);
		BattleScenario scenario;
		if (IsArena)
		{
			var duels = Battles.Select((b, i) => ArenaRequestValidation.Import(b, i, GrandArena is not null, owned)).ToArray();
			if (GrandArena is not null)
				scenario = new GrandArenaRequest(player, Settings, GrandArena.OpponentTeamLevel, duels) { OpponentEnhancements = BattlePlanner.Team(GrandArena.Knight, GrandArena.Roles ?? []) };
			else if (duels.Length == 1)
				scenario = new ArenaRequest(player, Settings, Arena!.OpponentTeamLevel, duels) { OpponentEnhancements = BattlePlanner.Team(Arena.Knight, Arena.Roles ?? []) };
			else throw new InvalidDataException("Arena describes exactly one battle.");
		}
		else
		{
			if (Battles.Any(b => b.ArenaOpponent is not null)) throw new InvalidDataException("Opponent is only valid for arena modes.");
			if (Labyrinth is not null)
			{
				Labyrinth.Validate(Player);
				var account = owned.ToDictionary(p => p.Key, p => BattleCharacter.FromUnit(p.Value, includeBonus: false));
				var roster = Labyrinth.UnitList.Select(u => u.ToMember(id => account[id])).ToArray();
				var recruited = roster.Where(m => m.Source == LabyrinthUnitSource.Player).Select(m => m.Character.Id).ToHashSet();
				var context = new LabyrinthContext(Labyrinth.QuestId, Labyrinth.Difficulty, Labyrinth.AlphaRupee, roster,
					Labyrinth.RelicList, Labyrinth.LabyrinthEnhanceNodeList, Labyrinth.StartState)
				{ OtherOwned = account.Values.Where(c => !recruited.Contains(c.Id)).ToArray() };
				if (Battles.Any(b => b.OperationList.Length != 0)) throw new NotSupportedException("Labyrinth battles do not support in-battle operations.");
				if (Battles.Any(b => b.Party is not { Length: 5 })) throw new InvalidDataException("Labyrinth v2 parties require five slots.");
				scenario = new LabyrinthRequest(player, Settings, context, Battles.Select(b => new LabyrinthRound(b.Party, b.Opening, b.Seed)).ToArray());
			}
			else if (Battles.Length == 1)
			{
				var b = Battles[0];
				scenario = ClanBattle!.ToScenario(player, Settings, new BattleRound(BattleParty.FromDeck(b.Party, owned, ClanBattle.SupportUnit()), b.Opening, b.Seed, b.Operations));
			}
			else throw new InvalidDataException("ClanBattle describes exactly one battle.");
		}
		scenario.Validate();
		return scenario;
	}
}

/// <summary>The player side. Server-shaped: undeclared fields are ignored.</summary>
public sealed record BattlePlayerInput(
	[property: JsonPropertyName("user_info"), JsonRequired] WireUserInfo UserInfo,
	[property: JsonPropertyName("unit_list"), JsonRequired] WireUnit[] UnitList,
	[property: JsonPropertyName("read_story_ids"), JsonRequired] int[] ReadStoryIds,
	[property: JsonPropertyName("unit_role_list"), JsonRequired] WireUnitRole[] UnitRoleList,
	[property: JsonPropertyName("ini_setting"), JsonRequired] WireIniSetting IniSetting,
	[property: JsonPropertyName("errm"), JsonRequired] int Errm,
	[property: JsonRequired] BattleReleases Releases,
	[property: JsonPropertyName("princess_knight_info")] WirePrincessKnight? PrincessKnightInfo = null,
	[property: JsonPropertyName("user_ex_equip")] WireExEquipment[]? UserExEquip = null)
{
	internal void Validate()
	{
		if (UserInfo is null || UnitList is null || ReadStoryIds is null || UnitRoleList is null || IniSetting is null || Releases is null)
			throw new InvalidDataException("Player requires user_info, unit_list, read_story_ids, unit_role_list, ini_setting and Releases.");
		Releases.Validate();
		if (UserInfo.TeamLevel <= 0) throw new InvalidDataException("user_info.team_level must be positive.");
		if (UnitList.Any(unit => unit is null) || UnitList.Select(unit => unit.Id).Distinct().Count() != UnitList.Length) throw new InvalidDataException("unit_list entries must be unique units.");
		if (UserExEquip?.Any(item => item is null) == true) throw new InvalidDataException("Null EX inventory entry.");
		var serials = (UserExEquip ?? Array.Empty<WireExEquipment>()).Select(item => item.SerialId).ToArray();
		if (serials.Distinct().Count() != serials.Length) throw new InvalidDataException("user_ex_equip serials must be unique.");
		if (UnitRoleList.Any(r => r is null) || UnitRoleList.Select(role => role.UnitRoleId).Distinct().Count() != UnitRoleList.Length) throw new InvalidDataException("unit_role_list roles must be unique.");
		if (IniSetting.BattleLogType is null || IniSetting.LogBarrier is null) throw new InvalidDataException("ini_setting requires battle_log_type and log_barrier.");
	}
}

/// <summary>Content switches shared by both sides and all waves of one request.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BattleReleases([property: JsonRequired] bool KnightEnhance)
{
	/// <summary>Whether role mastery uses a single damage bonus. Defaults to false. Only the separate physical and magic bonuses are supported.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public bool UnitRoleMixedDamageUp { get; init; }

	/// <summary>
	/// Whether owned characters above the team level keep their level in clan battles and the training ground.
	/// Defaults to true, the released state. Always written, so that a request keeps an explicit false.
	/// </summary>
	public bool ConnectRankForClanBattle { get; init; } = true;

	internal void Validate()
	{
		if (UnitRoleMixedDamageUp) throw new NotSupportedException("UnitRoleMixedDamageUp=true is not supported.");
	}

	// Recognize retired keys on older v2 and v3 requests without storing or emitting their values.
	[JsonInclude, JsonIgnore] private object ChangeRarity { init { } }
	[JsonInclude, JsonIgnore] private object SkillLevelSync { init { } }
	[JsonInclude, JsonIgnore] private object SlipDamageLogBarrier { init { } }
}

/// <summary>Device-local settings shared by every battle of the request.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BattleDeviceSettings(
	[property: JsonRequired] int FrameRate,
	[property: JsonRequired] bool ApplyOtherUserSkins,
	[property: JsonRequired] bool ResetSkillReserveEveryTime,
	[property: JsonRequired] bool AdvantageAndBreakdownBonusShows,
	[property: JsonRequired] bool MultiTargetFirst,
	[property: JsonRequired] bool TalentFormationBonusFirst,
	bool PlayMultiTargetAppearance = false)
{
	/// <summary>Skip the player's UB presentation. Defaults to false. Enemy and guest activations use their own presentation.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public bool UbSkipMode { get; init; }

	/// <summary>Take the UB cut-in callback path on every eligible cast. Defaults to false. The offline player emits completion only.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public bool PlayUbCutIn { get; init; }

	/// <summary>Formation bonus presentation: 0 every time, 1 never (default), 2 once with the supplied first-play marker.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public int? TalentFormationBonusConfirm { get; init; }

	internal void Validate()
	{
		if (FrameRate is not (30 or 60)) throw new NotSupportedException("Settings.FrameRate must be 30 or 60.");
		if (TalentFormationBonusConfirm is < 0 or > 2) throw new NotSupportedException("Settings.TalentFormationBonusConfirm must be 0, 1 or 2.");
	}
}

/// <summary>One battle of the sequence.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BattleEntryInput(
	[property: JsonRequired] int[] Party,
	[property: JsonRequired] BattleOpening Opening,
	[property: JsonRequired] int Seed,
	PlayerOperation[]? Operations = null,
	JsonElement? Opponent = null)
{
	// The v2 raw JSON accessor remains available to callers that already hold a server payload.
	[JsonIgnore]
	public JsonElement? Opponent
	{
		get => ArenaOpponent is null ? null : JsonSerializer.SerializeToElement(ArenaOpponent, BattleRequest.JsonOptions());
		init => ArenaOpponent = DecodeOpponent(value);
	}

	[JsonPropertyName("Opponent")]
	public ArenaDefenseInput? ArenaOpponent { get; init; } = DecodeOpponent(Opponent);

	private static ArenaDefenseInput? DecodeOpponent(JsonElement? value) => value is { ValueKind: not JsonValueKind.Null } json
		? json.Deserialize<ArenaDefenseInput>(BattleRequest.JsonOptions()) : null;

	[JsonConstructor]
	private BattleEntryInput(int[] party, BattleOpening opening, int seed, PlayerOperation[]? operations = null, ArenaDefenseInput? arenaOpponent = null)
		: this(party, opening, seed, operations, (JsonElement?)null)
	{
		ArenaOpponent = arenaOpponent;
	}
	internal PlayerOperation[] OperationList => Operations ?? Array.Empty<PlayerOperation>();
	internal BattleFormation Round() => new(Party, Opening, Seed, Operations);
}

/// <summary>Starting AUTO, speed (1, 2 or 4) and SET units of one battle. The UB SET switch (a UI convenience) is always on.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BattleOpening([property: JsonRequired] bool Auto, [property: JsonRequired] int Speed, [property: JsonRequired] int[] SetUnits)
{
	internal void Validate()
	{
		if (SetUnits is null) throw new InvalidDataException("Opening.SetUnits is required.");
		if (Speed is not (1 or 2 or 4)) throw new InvalidDataException("Opening.Speed must be 1, 2 or 4.");
	}
}

/// <summary>Clan battle boss scene: category 9 (<c>clan</c>) or the training-ground clan mode, category 32 (<c>trial</c>).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClanBattleInput(
	[property: JsonPropertyName("clan_battle_id"), JsonRequired] int ClanBattleId,
	[property: JsonPropertyName("phase"), JsonRequired] int Phase,
	[property: JsonPropertyName("order_num"), JsonRequired] int OrderNum,
	[property: JsonPropertyName("kind"), JsonRequired] string Kind,
	[property: JsonPropertyName("lap_num")] int? LapNum = null,
	[property: JsonPropertyName("boss_hp")] ClanBossHpInput? BossHp = null,
	[property: JsonPropertyName("limit_time")] int? LimitTime = null,
	[property: JsonPropertyName("quad_speed")] bool QuadSpeed = false,
	[property: JsonPropertyName("infinity_hp")] bool InfinityHp = false,
	[property: JsonPropertyName("support")] ClanSupportInput? Support = null)
{
	internal OpenPCR.Growth.RawSupportUnit? SupportUnit()
	{
		if (Support is not { } support) return null;
		if (support.UnitData is null || support.UnitData.Id != support.UnitId || support.UnitId <= 1)
			throw new InvalidDataException("ClanBattle.support unit_data must match unit_id.");
		return BattlePlanner.Support(support.UnitData);
	}

	internal ClanChallenge ToScenario(BattlePlayer player, BattleDeviceSettings settings, BattleRound battle) => Kind switch
	{
		"clan" when !InfinityHp => new ClanBattleRequest(player, settings, ClanBattleId, Phase, OrderNum, battle) { LapNum = LapNum, BossHp = BossHp, LimitTime = LimitTime, QuadSpeed = QuadSpeed },
		"clan" => throw new NotSupportedException("Infinity HP is supported only in a trial."),
		"trial" when BossHp is null && !QuadSpeed && LapNum is null && LimitTime is null => new ClanTrialRequest(player, settings, ClanBattleId, Phase, OrderNum, battle) { InfinityHp = InfinityHp },
		"trial" => throw new InvalidDataException("A trial takes neither lap_num, boss_hp, limit_time nor quad_speed."),
		_ => throw new InvalidDataException("ClanBattle.kind must be clan or trial.")
	};
}

/// <summary>Current boss HP state of a clan battle.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClanBossHpInput([property: JsonPropertyName("max_hp"), JsonRequired] long MaxHp, [property: JsonPropertyName("current_hp"), JsonRequired] long CurrentHp);

/// <summary>Selected training-ground support.</summary>
public sealed record ClanSupportInput([property: JsonPropertyName("unit_id"), JsonRequired] int UnitId, [property: JsonPropertyName("unit_data"), JsonRequired] WireSupportUnit UnitData);

/// <summary>Labyrinth context, as in <c>labyrinth/top</c> and <c>labyrinth/resume</c>. Undeclared fields are ignored.</summary>
public sealed record LabyrinthInput(
	[property: JsonPropertyName("quest_id"), JsonRequired] int QuestId,
	[property: JsonPropertyName("difficulty"), JsonRequired] int Difficulty,
	[property: JsonPropertyName("alpha_rupee"), JsonRequired] int AlphaRupee,
	[property: JsonPropertyName("unit_list"), JsonRequired] LabyrinthUnitInput[] UnitList,
	[property: JsonPropertyName("relic_list"), JsonRequired] LabyrinthRelicInput[] RelicList,
	[property: JsonPropertyName("labyrinth_enhance_node_list"), JsonRequired] int[] LabyrinthEnhanceNodeList,
	[property: JsonPropertyName("start_state")] LabyrinthExState? StartState = null)
{
	internal void Validate(BattlePlayerInput player)
	{
		if (UnitList is null || RelicList is null || LabyrinthEnhanceNodeList is null || UnitList.Any(unit => unit is null) || RelicList.Any(relic => relic is null))
			throw new InvalidDataException("Labyrinth requires unit_list, relic_list and labyrinth_enhance_node_list.");
		if (UnitList.Select(unit => unit.UnitId).Distinct().Count() != UnitList.Length) throw new InvalidDataException("Labyrinth unit_list entries must be unique.");
		foreach (var unit in UnitList)
			if (unit.UnitType == 1 && !player.UnitList.Any(owned => owned.Id == unit.UnitId)) throw new InvalidDataException("Labyrinth USER unit is not in Player.unit_list: " + unit.UnitId);
	}
}

/// <summary>Labyrinth owned unit; NPC entries (unit_type 2) carry their server unit_data.</summary>
public sealed record LabyrinthUnitInput(
	[property: JsonPropertyName("unit_id"), JsonRequired] int UnitId,
	[property: JsonPropertyName("unit_type"), JsonRequired] int UnitType,
	[property: JsonIgnore] WireUnit? UnitData = null)
{
	/// <summary>NPC metadata carried inside unit_data on the wire. The actual Connect Rank must be zero.</summary>
	[JsonIgnore] public int ConnectRankLimit { get; init; }

	// Extract only the NPC limit before passing the rest to the ordinary strict unit reader.
	[JsonInclude, JsonPropertyName("unit_data")]
	internal JsonObject? UnitPayload
	{
		get
		{
			if (UnitData is null) return null;
			var payload = JsonSerializer.SerializeToNode(UnitData, BattleRequest.JsonOptions())!.AsObject();
			if (ConnectRankLimit != 0) payload["connect_rank_limit"] = ConnectRankLimit;
			return payload;
		}
		init
		{
			if (value is null) return;
			if (value.Remove("connect_rank_limit", out var raw))
			{
				if (raw is not JsonValue limit || !limit.TryGetValue<int>(out int number))
					throw new JsonException("unit_data.connect_rank_limit must be an integer.");
				LabyrinthMember.ValidateLimit((LabyrinthUnitSource)UnitType, number);
				ConnectRankLimit = number;
			}
			UnitData = value.Deserialize<WireUnit>(BattleRequest.JsonOptions());
		}
	}

	internal LabyrinthMember ToMember(Func<int, BattleCharacter> owned)
	{
		var source = (LabyrinthUnitSource)UnitType;
		LabyrinthMember.ValidateLimit(source, ConnectRankLimit);
		var character = source switch
		{
			LabyrinthUnitSource.Player => owned(UnitId),
			LabyrinthUnitSource.Npc when UnitData is { } data && data.Id == UnitId => BattleCharacter.FromUnit(data),
			LabyrinthUnitSource.Npc => throw new InvalidDataException("Labyrinth NPC requires unit_data with the same id: " + UnitId),
			_ => throw new InvalidDataException("Labyrinth unit_type must be 1 (USER) or 2 (NPC): " + UnitId)
		};
		return new LabyrinthMember(character, source) { ConnectRankLimit = ConnectRankLimit };
	}
}

/// <summary>Labyrinth relic, in server order.</summary>
public sealed record LabyrinthRelicInput(
	[property: JsonPropertyName("relic_id"), JsonRequired] int RelicId,
	[property: JsonPropertyName("effected_count"), JsonRequired] int EffectedCount,
	[property: JsonPropertyName("enable"), JsonRequired] int Enable);
