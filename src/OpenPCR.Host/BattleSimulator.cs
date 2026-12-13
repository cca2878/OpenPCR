using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPCR.Growth;

namespace OpenPCR.Host;

/// <summary>A reusable read-only deployment. Each run owns and releases its session and database connections.</summary>
public sealed class BattleSimulator
{
	public const int DefaultMaxEngineFrames = 50000;
	public string ResourceRoot { get; }
	public string MasterVersion { get; }

	public BattleSimulator(string resourceRoot, string masterVersion)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(resourceRoot);
		if (!ResourceDatabases.IsMasterVersion(masterVersion)) throw new ArgumentException("Master version must be twelve digits.", nameof(masterVersion));
		ResourceRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(resourceRoot));
		MasterVersion = masterVersion;
	}

	internal ResourceDatabases OpenDatabases() => new(ResourceRoot, MasterVersion);

	/// <summary>Calculate the owned character's display power (UniqueData.Power) under this deployment.</summary>
	public int CalculateCharacterPower(BattlePlayer player, BattleCharacter character)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(character);
		player.Validate();
		using var preparation = BattleSession.BeginPreparation();
		using var master = ResourceDatabases.OpenMaster(ResourceRoot, MasterVersion);
		var raw = character.ToRaw();
		using var calculator = new GrowthCalculator(BattlePlanner.Growth(MasterVersion, player, [raw]), master, MasterVersion);
		return calculator.CalculateCharacterPower(raw.Id);
	}

	/// <summary>
	/// Open this deployment's masterdata to expand declarations into explicit growth. <paramref name="releases"/> are the
	/// account's release switches; rarity change decides which rarity selects evolved skills.
	/// </summary>
	public GrowthResolver OpenGrowth(BattleReleases releases) => new(ResourceDatabases.OpenMaster(ResourceRoot, MasterVersion), releases);

	/// <summary>
	/// Growth the game would not allow: levels, ranks and enhancements above their caps, items in the wrong slot, skills in
	/// slots the rank has not opened. The findings are for review; preparation and runs accept such values as given.
	/// </summary>
	public IReadOnlyList<GrowthFinding> Check(BattleScenario scenario)
	{
		ArgumentNullException.ThrowIfNull(scenario);
		scenario.Validate();
		using var master = ResourceDatabases.OpenMaster(ResourceRoot, MasterVersion);
		return GrowthChecks.Check(scenario, new GrowthMasterData(master));
	}

	/// <summary>Import a v2 request after checking the version it was authored for.</summary>
	public BattleScenario Import(BattleRequest document)
	{
		ArgumentNullException.ThrowIfNull(document);
		RequireVersion(document.MasterVersion);
		return document.ToScenario();
	}

	/// <summary>Import a v3 document after checking the version it was authored for.</summary>
	public BattleScenario Import(BattleDocument document)
	{
		ArgumentNullException.ThrowIfNull(document);
		document.Validate();
		RequireVersion(document.MasterVersion);
		return document.Scenario;
	}

	private void RequireVersion(string version)
	{
		if (version != MasterVersion) throw new InvalidDataException($"Resource version mismatch: input requires {version}, simulator uses {MasterVersion}.");
	}

	public BattleSequence Start(BattleScenario request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
		=> BattleSequence.Start(request, this, maxEngineFrames, progress, clock);

	public PreparedBattle Prepare(BattleScenario request) => BattlePreparer.Prepare(request, this);

	/// <summary>Prepare a specific PvP wave by zero-based index.</summary>
	public PreparedArenaBattle Prepare(ArenaChallenge request, int index) => ArenaBattlePreparer.Prepare(request, this, index);

	public BattleSession CreateSession(PreparedBattle battle, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		ArgumentNullException.ThrowIfNull(battle);
		ArgumentNullException.ThrowIfNull(battle.Inputs);
		RequireVersion(battle.Inputs.Products.MasterVersion);
		if (battle.Inputs.ResourceRoot is { } preparedRoot && !string.Equals(preparedRoot, ResourceRoot,
			OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
			throw new InvalidDataException($"Battle prepared under {preparedRoot}; simulator uses {ResourceRoot}.");
		return BattleSession.Create(battle, new BattleRunOptions(ResourceRoot, maxEngineFrames), progress, clock: clock);
	}

	public BattleReport<ClanBattleSettlement> Run(ClanChallenge request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
		=> BattleReport<ClanBattleSettlement>.From(Run((BattleScenario)request, maxEngineFrames, progress, clock).Battles.Single());

	public BattleReport<ArenaWaveSettlement> Run(ArenaRequest request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
		=> BattleReport<ArenaWaveSettlement>.From(Run((BattleScenario)request, maxEngineFrames, progress, clock).Battles.Single());

	public GrandArenaResult Run(GrandArenaRequest request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		var result = Run((BattleScenario)request, maxEngineFrames, progress, clock);
		var battles = result.Battles.Select(BattleReport<ArenaWaveSettlement>.From).ToArray();
		var score = ArenaMatchScore.FromResults(Elements.eBattleCategory.GRAND_ARENA, battles.Where(b => b.Settlement is not null).Select(b => b.Settlement!.Result).ToArray());
		return new(result.Status, Array.AsReadOnly(battles), score);
	}

	public LabyrinthChallengeResult Run(LabyrinthRequest request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		var result = Run((BattleScenario)request, maxEngineFrames, progress, clock);
		var parties = result.Battles.Select(e => new LabyrinthPartyResult(e.Index, e.Battle, (LabyrinthSettlement?)e.Settlement, e.Next)).ToArray();
		return new(result.Status, Array.AsReadOnly(parties), (LabyrinthExFinishRequest?)result.Outcome);
	}

	/// <summary>Run a scenario whose concrete mode is determined by the caller at runtime.</summary>
	public BattleSequenceResult Run(BattleScenario request, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var sequence = Start(request, maxEngineFrames, progress, clock);
		return sequence.RunToEnd();
	}

	public BattleWaveResult Run(PreparedBattle battle, int maxEngineFrames = DefaultMaxEngineFrames, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var session = CreateSession(battle, maxEngineFrames, progress, clock);
		session.RunToEnd();
		return session.ReadEntry();
	}
}
