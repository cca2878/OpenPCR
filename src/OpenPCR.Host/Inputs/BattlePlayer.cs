using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPCR.Growth;

namespace OpenPCR.Host;

public sealed record DamageLogBarrier(int Coefficient, int Threshold);

/// <summary>Account-wide inputs shared by the characters on the player's side.</summary>
public sealed record BattlePlayer(int TeamLevel, BattleReleases Releases, int EnergyRecoveryRateMax, DamageLogBarrier DamageBarrier)
{
	public Dictionary<string, int> LogSwitches { get; init; } = new();
	public int[] ReadStoryIds { get; init; } = [];
	public RawTeamEnhance Enhancements { get; init; } = new(null, Array.Empty<RawUnitRole>());
	public RawExEquipment[] ExInventory { get; init; } = [];

	internal void Validate()
	{
		if (TeamLevel <= 0 || Releases is null || LogSwitches is null || DamageBarrier is null || ReadStoryIds is null || ExInventory is null || Enhancements is null)
			throw new InvalidDataException("A player requires a positive team level, release switches, logging and explicit growth inputs.");
		Releases.Validate();
		if (ExInventory.Any(e => e is null) || ExInventory.Select(e => e.SerialId).Distinct().Count() != ExInventory.Length)
			throw new InvalidDataException("Player EX inventory serials must be unique.");
		CheckTeam(Enhancements);
	}
	internal static void CheckTeam(RawTeamEnhance? team)
	{
		if (team is null) return;
		if (team.Roles is null || team.Roles.Any(r => r is null || r.SlotLevels?.Count != 4 || r.EnhanceLevels?.Count != 4) ||
			team.Roles.Select(r => r.UnitRoleId).Distinct().Count() != team.Roles.Count)
			throw new InvalidDataException("Team roles require unique IDs and four slot and enhancement levels.");
		if (team.PrincessKnight is { } k && (k.TalentLevels is null || k.LastEnhancedPageNodes is null ||
			k.TalentLevels.Any(v => v is null) || k.LastEnhancedPageNodes.Any(v => v is null)))
			throw new InvalidDataException("Missing knight enhancement entries.");
	}
	internal static RawTeamEnhance CopyTeam(RawTeamEnhance t) => new(t.PrincessKnight is { } k ? k with
	{
		TalentLevels = k.TalentLevels.ToArray(),
		LastEnhancedPageNodes = k.LastEnhancedPageNodes.ToArray()
	} : null, t.Roles.Select(r => r with { SlotLevels = r.SlotLevels.ToArray(), EnhanceLevels = r.EnhanceLevels.ToArray() }).ToArray());
	internal BattlePlayer Copy() => this with
	{
		ReadStoryIds = ReadStoryIds.ToArray(),
		Enhancements = CopyTeam(Enhancements),
		LogSwitches = new(LogSwitches, LogSwitches.Comparer),
		ExInventory = ExInventory.Select(e => e with { SubStatus = e.SubStatus?.ToArray() }).ToArray()
	};
	internal static BattlePlayer FromInput(BattlePlayerInput p) => new(p.UserInfo.TeamLevel, p.Releases, p.Errm,
		new(p.IniSetting.LogBarrier.Coefficient, p.IniSetting.LogBarrier.Threshold))
	{
		LogSwitches = p.IniSetting.BattleLogType,
		ReadStoryIds = p.ReadStoryIds,
		Enhancements = BattlePlanner.Team(p.PrincessKnightInfo, p.UnitRoleList),
		ExInventory = (p.UserExEquip ?? []).Select(e => new RawExEquipment(e.SerialId, e.ExEquipmentId, e.EnhancementPt, e.Rank, BattlePlanner.SubStatuses(e.SubStatus))).ToArray()
	};
}
