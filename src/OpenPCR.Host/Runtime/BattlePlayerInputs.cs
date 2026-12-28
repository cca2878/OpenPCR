using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using Elements.Battle;

namespace OpenPCR.Host;

/// <summary>Session-owned player inputs. An operation acts on the first battle frame whose frame number (BattleFrame) or
/// time-limit frame (BattleClock) is not earlier than its anchor. The opening controls apply before the first enabled
/// Update; anchored operations apply inside that battle frame, immediately before BattleUnionBurstController reads the
/// controls, so the frame's own counters decide them.</summary>
internal sealed class BattlePlayerInputs
{
	private sealed record Operation(string Kind, int UnitId, bool Value);
	private Dictionary<int, List<Operation>> clocks = new(), frames = new();
	private readonly List<Operation> initialControls = new();
	private readonly int[] playerIds;
	private readonly float start;
	private bool opened;
	private int lastClock = -1, lastFrame = -1;
	private int minimumClock, minimumFrame;
	private static void Add(Dictionary<int, List<Operation>> target, int frame, Operation operation)
	{
		if (frame < 0) throw new InvalidDataException("Player operation precedes the prepared battle start.");
		if (!target.TryGetValue(frame, out var list)) target.Add(frame, list = new());
		list.Add(operation);
	}
	internal BattlePlayerInputs(float startTime, IReadOnlyList<int> playerIds, BattleExecutionInputs timeline)
	{
		start = startTime;
		this.playerIds = playerIds.ToArray();
		if (this.playerIds.Distinct().Count() != this.playerIds.Length) throw new InvalidDataException("Duplicate converted player identity.");
		initialControls.Add(new("auto_mode", 0, timeline.Auto));
		var originals = playerIds.Select(UnitUtility.GetOriginalUnitId).ToHashSet();
		if (timeline.ReserveUnitIds.Except(originals).Any()) throw new InvalidDataException("Initial reserve target is absent from party.");
		foreach (int id in playerIds) initialControls.Add(new("ub_set_mode", id, timeline.ReserveUnitIds.Contains(UnitUtility.GetOriginalUnitId(id))));
		ReplaceFuture(timeline.Operations);
	}
	internal PlayerInputState Read()
	{
		static IEnumerable<PlayerOperation> Pending(Dictionary<int, List<Operation>> source, PlayerOperationAnchor anchor) =>
			source.OrderBy(pair => pair.Key).SelectMany(pair => pair.Value.Select(op => new PlayerOperation(anchor, pair.Key, op.Kind, op.UnitId, op.Value)));
		return new(start, lastFrame, lastClock, minimumFrame, minimumClock, playerIds.ToArray(),
			Pending(frames, PlayerOperationAnchor.BattleFrame).Concat(Pending(clocks, PlayerOperationAnchor.BattleClock)).ToArray());
	}
	internal void ReplaceFuture(IReadOnlyList<PlayerOperation> operations)
	{
		var nextClocks = new Dictionary<int, List<Operation>>();
		var nextFrames = new Dictionary<int, List<Operation>>();
		foreach (var operation in operations)
		{
			if (operation is null) throw new ArgumentException("An operation cannot be null.", nameof(operations));
			if (!Enum.IsDefined(operation.Anchor)) throw new ArgumentException("Unknown operation anchor.", nameof(operations));
			int minimum = operation.Anchor == PlayerOperationAnchor.BattleFrame ? minimumFrame : minimumClock;
			if (operation.At < minimum) throw new ArgumentException($"Operation anchor {operation.At} precedes the editable {operation.Anchor} boundary {minimum}.", nameof(operations));
			if (operation.Kind is not ("auto_mode" or "ub_set_mode" or "manual_ub")) throw new ArgumentException("Unknown player operation: " + operation.Kind, nameof(operations));
			if (operation.Kind == "auto_mode" ? operation.UnitId != 0 : !playerIds.Contains(operation.UnitId)) throw new ArgumentException("Operation target must be a prepared player battle identity (AUTO uses 0): " + operation.UnitId, nameof(operations));
			if (operation.Kind == "manual_ub" && operation.Value) throw new ArgumentException("manual_ub has no boolean value; use false.", nameof(operations));
			Add(operation.Anchor == PlayerOperationAnchor.BattleFrame ? nextFrames : nextClocks, operation.At, new(operation.Kind, operation.UnitId, operation.Value));
		}
		// Publish only after validating the entire batch. No controls or RNG are touched by editing.
		clocks = nextClocks; frames = nextFrames;
	}
	/// <summary>At a frame boundary: the next battle frame is FrameCount + 1, and its time-limit frame is the current one
	/// or the one after, so any anchor not earlier than these still reaches a future frame. Before the first enabled
	/// Update nothing has been consumed.</summary>
	internal void UpdateBoundary(BattleManager manager)
	{
		minimumFrame = opened ? (int)manager.FrameCount + 1 : 0;
		minimumClock = opened ? Clock(manager) : 0;
	}
	private int Clock(BattleManager manager) => (int)(((double)start - manager.TimeLimit) / manager.DeltaTime + 0.5);
	/// <summary>Opening controls, before the first enabled Update. Native footer callbacks run from UICamera.Update
	/// (execution order -90), which precedes BattleManager.Update (order 0).</summary>
	internal void Open(BattleManager manager, UnitUiCtrl ui)
	{
		if (opened) return;
		opened = true;
		lastFrame = (int)manager.FrameCount; lastClock = Clock(manager);
		Apply(manager, ui, initialControls);
	}
	/// <summary>Inside a battle frame, before BattleUnionBurstController.TryExecUnionBurst reads SET, AUTO and the UB
	/// trying flags: FrameCount and TimeLimit already describe this frame. No earlier code in the frame reads these
	/// controls, so this is the same as applying them before the frame.</summary>
	internal void Dispatch(BattleManager manager, UnitUiCtrl ui)
	{
		if (!opened || frames.Count == 0 && clocks.Count == 0) return;
		int frame = (int)manager.FrameCount;
		int clock = Clock(manager);
		var dueFrames = Due(ref frames, frame);
		var dueClocks = Due(ref clocks, clock);
		if (dueFrames.Length == 0 && dueClocks.Length == 0) return;
		lastFrame = frame; lastClock = clock;
		// Frame anchors first, then clock anchors; each in anchor order, then submission order.
		foreach (var operations in dueFrames) Apply(manager, ui, operations);
		foreach (var operations in dueClocks) Apply(manager, ui, operations);
	}
	/// <summary>Detach the due groups before dispatch so a Native callback cannot reapply them. Published timelines are
	/// never mutated in place.</summary>
	private static List<Operation>[] Due(ref Dictionary<int, List<Operation>> source, int now)
	{
		if (source.Count == 0 || source.Keys.Min() > now) return Array.Empty<List<Operation>>();
		var due = source.Where(pair => pair.Key <= now).OrderBy(pair => pair.Key).Select(pair => pair.Value).ToArray();
		source = source.Where(pair => pair.Key > now).ToDictionary(pair => pair.Key, pair => pair.Value);
		return due;
	}
	private static void Apply(BattleManager manager, UnitUiCtrl ui, IEnumerable<Operation> operations)
	{
		foreach (var operation in operations)
		{
			if (operation.Kind == "auto_mode") { ui.SetAutoMode(operation.Value); continue; }
			var unit = manager.UnitList.SingleOrDefault(value => value.UnitId == operation.UnitId) ?? throw new InvalidDataException("Operation target is not a prepared player: " + operation.UnitId);
			if (operation.Kind == "ub_set_mode") ui.SkillReserves[unit.UnitId] = operation.Value;
			else
			{
				// Native ExecReserveSKill uses the footer's actual slot, not UnitCtrl.Index.
				int slot = Array.IndexOf(ui.UnitCtrls, unit);
				if (slot < 0) throw new InvalidDataException("Operation target has no player footer slot: " + operation.UnitId);
				RuntimeBinding.Call(ui, "performTapPanelAction", slot, true, false);
			}
		}
	}
}
