using global::OpenPCR.Runtime.Api;
using global::OpenPCR.Runtime.Impl;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace OpenPCR.Host;

/// <summary>Ordered Update/end-of-frame driver for explicitly prepared resource coroutines.</summary>
internal sealed class PreparedCoroutineDriver : IDisposable
{
	private static readonly Func<WaitForSeconds, float> waitSecondsGetter = CompileWaitSecondsGetter();
	private static Func<WaitForSeconds, float> CompileWaitSecondsGetter()
	{
		var field = typeof(WaitForSeconds).GetField("m_Seconds", RuntimeBinding.Members) ?? throw new MissingFieldException(typeof(WaitForSeconds).FullName, "m_Seconds");
		var target = Expression.Parameter(typeof(WaitForSeconds));
		return Expression.Lambda<Func<WaitForSeconds, float>>(Expression.Field(target, field), target).Compile();
	}
	private sealed class Routine
	{
		internal const byte YieldNone = 0;
		internal const byte YieldSeconds = 1;
		internal const byte YieldEndOfFrame = 2;
		internal const byte YieldCustom = 3;
		internal readonly MonoBehaviour Owner;
		// A component never changes its GameObject; Start read it through the live-ownership check.
		internal readonly GameObject OwnerObject;
		internal readonly Coroutine Handle;
		internal readonly IEnumerator Iterator;
		// Unity runs a yielded IEnumerator as a nested coroutine; the parent resumes when it finishes.
		internal readonly Stack<IEnumerator> Parents = new();
		internal IEnumerator Current;
		internal object? Yield;
		internal CustomYieldInstruction? YieldCondition;
		internal int StartedFrame;
		internal float Remaining;
		internal byte YieldKind;
		internal bool Removed;
		internal Routine(MonoBehaviour owner, GameObject ownerObject, IEnumerator iterator, int frame)
		{
			Owner = owner; OwnerObject = ownerObject; Iterator = iterator; Current = iterator; StartedFrame = frame;
			Handle = (Coroutine)RuntimeHelpers.GetUninitializedObject(typeof(Coroutine));
		}
	}
	private readonly List<Routine> routines = new();
	private readonly List<Func<bool>> updateContinuations = new();
	private int frame;
	private bool anyRemoved;
	public PreparedCoroutineDriver() => PreparedCoroutineOperations.Initialize(Start, Stop, StopAll, updateContinuations.Add);
	private object Start(object owner, IEnumerator iterator)
	{
		var component = (MonoBehaviour)owner;
		// Inactive owners return null without advancing the supplied iterator.
		var gameObject = component.gameObject;
		if (!gameObject.activeInHierarchy) return null!;
		var routine = new Routine(component, gameObject, iterator, frame);
		routines.Add(routine);
		Advance(routine);
		return routine.Handle;
	}
	private void Stop(object owner, object token)
	{
		foreach (var routine in routines)
			if (ReferenceEquals(owner, routine.Owner) && (ReferenceEquals(token, routine.Handle) || ReferenceEquals(token, routine.Iterator))) { routine.Removed = true; anyRemoved = true; }
	}
	private void StopAll(object owner)
	{
		foreach (var routine in routines) if (ReferenceEquals(owner, routine.Owner)) { routine.Removed = true; anyRemoved = true; }
	}
	private void Advance(Routine routine)
	{
		while (!routine.Current.MoveNext())
		{
			if (routine.Parents.Count == 0) { routine.Removed = true; anyRemoved = true; return; }
			routine.Current = routine.Parents.Pop();
		}
		var yielded = routine.Current.Current;
		routine.Yield = yielded;
		if (yielded is null)
		{
			routine.YieldKind = Routine.YieldNone;
			routine.YieldCondition = null;
			return;
		}
		if (yielded is CustomYieldInstruction custom)
		{
			routine.YieldKind = Routine.YieldCustom;
			routine.YieldCondition = custom;
			return;
		}
		if (yielded is IEnumerator nested)
		{
			routine.Parents.Push(routine.Current);
			routine.Current = nested;
			Advance(routine);
			return;
		}
		if (yielded is WaitForSeconds seconds)
		{
			routine.YieldKind = Routine.YieldSeconds;
			routine.YieldCondition = null;
			routine.Remaining = waitSecondsGetter(seconds);
			return;
		}
		if (yielded is WaitForEndOfFrame)
		{
			routine.YieldKind = Routine.YieldEndOfFrame;
			routine.YieldCondition = null;
			return;
		}
		throw new NotSupportedException("Coroutine yield requires its Native scheduling producer: " + yielded.GetType().FullName);
	}
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private void CompactRemoved()
	{
		if (!anyRemoved) return;
		anyRemoved = false;
		int write = 0;
		for (int read = 0, count = routines.Count; read < count; read++)
		{
			var routine = routines[read];
			if (!routine.Removed) routines[write++] = routine;
		}
		if (write < routines.Count) routines.RemoveRange(write, routines.Count - write);
	}
	// The Update runner precedes behaviour Update. Each YieldPromise completes on its first poll.
	// The runner fills that first hole from the tail. A re-yield joins the next Update pass.
	internal void ResumeUpdateContinuations()
	{
		int count = updateContinuations.Count;
		if (count == 0) return;
		for (int i = 0; i < count; i++)
		{
			var resume = updateContinuations[i == 0 ? 0 : count - i];
			if (resume()) updateContinuations.Add(resume);
		}
		updateContinuations.RemoveRange(0, count);
	}

	public void BeginFrame(int nextFrame)
	{
		if (nextFrame <= frame) throw new ArgumentOutOfRangeException(nameof(nextFrame));
		frame = nextFrame;
	}
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public void Update()
	{
		// Routines started during this pass are appended past the initial count and removals wait for CompactRemoved, so
		// iterating that prefix preserves order and keeps them from receiving a second MoveNext.
		for (int index = 0, count = routines.Count; index < count; index++)
		{
			var routine = routines[index];
			if (routine.Removed) continue;
			if (!routine.Owner || !routine.OwnerObject.activeInHierarchy) { routine.Removed = true; anyRemoved = true; continue; }
			byte kind = routine.YieldKind;
			if (routine.StartedFrame == frame || kind == Routine.YieldEndOfFrame) continue;
			if (kind == Routine.YieldSeconds)
			{
				routine.Remaining -= Time.deltaTime;
				if (routine.Remaining > 0) continue;
			}
			else if (kind == Routine.YieldCustom && routine.YieldCondition!.keepWaiting) continue;
			Advance(routine);
		}
		CompactRemoved();
	}
	public void EndFrame()
	{
		for (int index = 0, count = routines.Count; index < count; index++)
		{
			var routine = routines[index];
			if (!routine.Removed && routine.YieldKind == Routine.YieldEndOfFrame && routine.Owner && routine.OwnerObject.activeInHierarchy) Advance(routine);
		}
		CompactRemoved();
	}
	public void Dispose() { updateContinuations.Clear(); routines.Clear(); anyRemoved = false; PreparedCoroutineOperations.EndSession(); }
}
