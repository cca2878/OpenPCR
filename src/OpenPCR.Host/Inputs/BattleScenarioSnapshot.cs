using System.Linq;

namespace OpenPCR.Host;

/// <summary>Capture caller-owned collections once, before the first session of a sequence.</summary>
internal static class BattleScenarioSnapshot
{
	internal static BattleScenario Copy(BattleScenario request)
	{
		var player = request.Player.Copy();
		return request switch
		{
			ArenaRequest arena => arena with
			{
				Player = player,
				Party = arena.Party.Copy(),
				Opponent = arena.Opponent with
				{
					Party = arena.Opponent.Party.Copy(),
					Enhancements = arena.Opponent.Enhancements is { } team ? BattlePlayer.CopyTeam(team) : null
				}
			},
			GrandArenaRequest grand => new GrandArenaRequest(player, request.Settings, grand.OpponentTeamLevel, grand.Battles.Select(Copy).ToArray(), grand.OpponentEnhancements is { } grandTeam ? BattlePlayer.CopyTeam(grandTeam) : null),
			ClanBattleRequest clan => clan with { Player = player, Battle = Copy(clan.Battle) },
			LabyrinthRequest lab => new LabyrinthRequest(player, request.Settings, lab.Labyrinth with
			{
				Roster = lab.Labyrinth.Roster.Select(m => m with { Character = m.Character.Copy() }).ToArray(),
				OtherOwned = lab.Labyrinth.OtherOwned.Select(c => c.Copy()).ToArray(),
				Relics = lab.Labyrinth.Relics.ToArray(),
				EnhanceNodes = lab.Labyrinth.EnhanceNodes.ToArray(),
				StartState = lab.Labyrinth.StartState?.Copy()
			}, lab.Battles.Select(Copy).ToArray()),
			_ => throw new System.NotSupportedException("Unknown battle scenario.")
		};
	}
	private static BattleRound Copy(BattleRound b) => b with
	{
		Party = b.Party.Copy(),
		Opening = b.Opening with { SetUnits = b.Opening.SetUnits.ToArray() },
		Operations = b.Operations?.ToArray()
	};
	private static LabyrinthRound Copy(LabyrinthRound b) => b with
	{
		Party = b.Party.ToArray(),
		Opening = b.Opening with { SetUnits = b.Opening.SetUnits.ToArray() }
	};
	private static ArenaDuel Copy(ArenaDuel b) => b with { Attackers = b.Attackers.Copy(), Defenders = b.Defenders.Copy() };
}
