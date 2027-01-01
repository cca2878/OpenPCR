using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenPCR.Host;

/// <summary>One battle of a run: its common result, the mode settlement once completed, and the next battle's start state.</summary>
/// <param name="Settlement">The mode's local wave settlement; null until completed.</param>
/// <param name="Next">Start state of the next EX party; null when this battle ended the run or did not complete.</param>
public sealed record BattleWaveResult(int Index, BattleResult Battle, BattleSettlement? Settlement, LabyrinthExState? Next)
{
	internal BattleWaveResult Copy() => this with
	{
		Battle = Battle with { Units = Battle.Units.ToArray(), ScriptExceptions = Battle.ScriptExceptions?.ToArray() },
		Settlement = Settlement?.Copy(),
		Next = Next?.Copy()
	};
}

/// <summary>Reason the sequence may be stepped, advanced, or stopped.</summary>
public enum BattleSequenceStatus { Running, ReadyToAdvance, Completed, FrameLimitReached, MissingParty, Faulted }


/// <summary>Observed waves and completion state of a running or finished challenge.</summary>
public sealed record BattleSequenceResult(BattleSequenceStatus Status, IReadOnlyList<BattleWaveResult> Battles, BattleOutcome? Outcome)
{
	public bool Completed => Status == BattleSequenceStatus.Completed;
}

/// <summary>
/// Runs a request's battle sequence in one process. Labyrinth EX carries a settlement to the next party;
/// Grand Arena starts independent parties until one side wins twice. Only one battle is active at a time;
/// checkpoints taken on <see cref="Current"/> are valid until <see cref="Advance"/>.
/// </summary>
public sealed class BattleSequence : IDisposable
{
	private readonly BattleScenario request;
	private readonly BattleSimulator simulator;
	private readonly int maxEngineFrames;
	private readonly Action<BattleProgress>? progress;
	private readonly BattleUpdateClock? clock;
	private readonly List<BattleWaveResult> finished = new();
	private bool disposed;

	/// <summary>The active battle.</summary>
	public BattleSession Current
	{
		get { RequireActive(); return current ?? throw new InvalidOperationException("No active battle after a failed transition.", TransitionError); }
	}
	private BattleSession? current;
	/// <summary>Failure starting the battle at Index. Earlier entries remain readable.</summary>
	public Exception? TransitionError { get; private set; }
	/// <summary>Zero-based index of the active battle in Battles.</summary>
	public int Index { get; private set; }
	private LabyrinthExState? state;
	/// <summary>Detached starting state of the active or attempted EX party.</summary>
	public LabyrinthExState? State => state?.Copy();

	private BattleSequence(BattleScenario request, BattleSimulator simulator, int maxEngineFrames, Action<BattleProgress>? progress, BattleUpdateClock? clock)
	{
		this.request = BattleScenarioSnapshot.Copy(request); this.simulator = simulator; this.maxEngineFrames = maxEngineFrames; this.progress = progress; this.clock = clock;
		current = Create((this.request as LabyrinthRequest)?.Labyrinth.StartState);
	}

	/// <summary>Prepare and create the first battle (for EX: party 0, or Labyrinth.start_state).</summary>
	public static BattleSequence Start(BattleRequest request, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(options);
		var simulator = new BattleSimulator(options.Resources, request.MasterVersion);
		return simulator.Start(simulator.Import(request), options.MaxEngineFrames, progress, clock);
	}

	/// <summary>Prepare and create the first battle of a v3 document.</summary>
	public static BattleSequence Start(BattleDocument document, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		ArgumentNullException.ThrowIfNull(document);
		ArgumentNullException.ThrowIfNull(options);
		var simulator = new BattleSimulator(options.Resources, document.MasterVersion);
		return simulator.Start(simulator.Import(document), options.MaxEngineFrames, progress, clock);
	}

	internal static BattleSequence Start(BattleScenario request, BattleSimulator simulator, int maxEngineFrames, Action<BattleProgress>? progress, BattleUpdateClock? clock)
	{
		ArgumentNullException.ThrowIfNull(request);
		if (maxEngineFrames <= 0) throw new ArgumentOutOfRangeException(nameof(maxEngineFrames));
		request.Validate();
		return new(request, simulator, maxEngineFrames, progress, clock);
	}

	/// <summary>Run every battle of the request and return the result.</summary>
	public static BattleRunResult Run(BattleRequest request, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var sequence = Start(request, options, progress, clock);
		var result = sequence.RunToEnd();
		if (result.Status == BattleSequenceStatus.MissingParty) throw new InvalidDataException("GrandArena is undecided; supply the third party and its seed.");
		return BattleRunResult.From(result);
	}

	/// <summary>Run every battle of a v3 document. An undecided Grand Arena is reported by Status MissingParty.</summary>
	public static BattleResultDocument Run(BattleDocument document, BattleRunOptions options, Action<BattleProgress>? progress = null, BattleUpdateClock? clock = null)
	{
		using var sequence = Start(document, options, progress, clock);
		return BattleResultDocument.From(document.Scenario, sequence.RunToEnd());
	}

	private BattleSession Create(LabyrinthExState? state, bool? talentFormationBonusFirst = null)
	{
		PreparedBattle prepared;
		if (request is ArenaChallenge arena)
			prepared = simulator.Prepare(arena, Index);
		else if (request is LabyrinthRequest labyrinth)
		{
			if (talentFormationBonusFirst is bool first)
				labyrinth = labyrinth with { Settings = labyrinth.Settings with { TalentFormationBonusFirst = first } };
			var lab = LabyrinthBattlePreparer.Prepare(labyrinth, simulator, state);
			this.state = lab.State;
			Index = lab.State?.PartyIndex ?? 0;
			prepared = lab;
		}
		else prepared = simulator.Prepare(request);
		return simulator.CreateSession(prepared, maxEngineFrames, progress, clock);
	}

	private bool IsEx => state is not null;
	private ArenaMatchScore ArenaScore() => ArenaMatchScore.FromResults(request is GrandArenaRequest ? Elements.eBattleCategory.GRAND_ARENA : Elements.eBattleCategory.ARENA,
		finished.Select(entry => ((ArenaWaveSettlement)entry.Settlement!).Result).Append(Current.ReadArenaSettlement().Result).ToArray());

	public BattleSequenceStatus Status
	{
		get
		{
			RequireActive();
			if (current is null || current.IsFaulted) return BattleSequenceStatus.Faulted;
			if (!current.Completed) return current.Exhausted ? BattleSequenceStatus.FrameLimitReached : BattleSequenceStatus.Running;
			if (request is ArenaChallenge && !ArenaScore().Completed)
				return Index + 1 < request.BattleCount ? BattleSequenceStatus.ReadyToAdvance : BattleSequenceStatus.MissingParty;
			if (IsEx && !current.ReadLabyrinthExSettlement().IsFinalTeam) return BattleSequenceStatus.ReadyToAdvance;
			return BattleSequenceStatus.Completed;
		}
	}
	public bool CanAdvance => Status == BattleSequenceStatus.ReadyToAdvance;
	public bool IsComplete => Status == BattleSequenceStatus.Completed;

	/// <summary>The active battle's entry; the settlement is present once it completed.</summary>
	public BattleWaveResult ReadEntry() => Current.ReadEntry();

	/// <summary>Finish the active party and enter the next battle under the mode's carry-over rules.</summary>
	public void Advance()
	{
		var status = Status;
		if (status == BattleSequenceStatus.MissingParty) throw new InvalidDataException("GrandArena is undecided; supply the third party and its seed.");
		if (status != BattleSequenceStatus.ReadyToAdvance) throw new InvalidOperationException("Cannot advance a sequence in state " + status + ".");
		var entry = ReadEntry();
		// The local presentation history belongs to this EX challenge, not the detached settlement.
		bool? first = IsEx && request.Settings.TalentFormationBonusConfirm is 0 or 2 ? Current.TalentFormationBonusFirst : null;
		finished.Add(entry);
		Index = entry.Index + 1;
		var previous = Current;
		current = null;
		state = entry.Next;
		try
		{
			previous.Dispose();
			current = Create(state, first);
		}
		catch (Exception error) { TransitionError = error; throw; }
	}

	/// <summary>Run the active and remaining battles until the run ends or a battle exhausts its frame budget.</summary>
	public BattleSequenceResult RunToEnd()
	{
		RequireActive();
		while (true)
		{
			Current.RunToEnd();
			if (!Current.Completed || !CanAdvance) return ReadResult();
			Advance();
		}
	}

	/// <summary>Battles finished so far plus the active one; the outcome is present once the run ended.</summary>
	public BattleSequenceResult ReadResult()
	{
		RequireActive();
		var status = Status;
		var battles = finished.Select(e => e.Copy()).ToList();
		if (status != BattleSequenceStatus.Faulted) battles.Add(ReadEntry());
		bool complete = status == BattleSequenceStatus.Completed;
		BattleOutcome? outcome = complete && battles[^1].Settlement is LabyrinthExBattleSettlement ex ? ex.FinishRequest : null;
		if (complete && request is GrandArenaRequest)
		{
			var score = ArenaScore();
			outcome = new ArenaSeriesOutcome(score.AttackerWins, score.DefenderWins);
		}
		return new(status, battles.AsReadOnly(), outcome);
	}

	private void RequireActive() { if (disposed) throw new ObjectDisposedException(nameof(BattleSequence)); }
	public void Dispose()
	{
		if (disposed) return;
		current?.Dispose();
		disposed = true;
	}
}
