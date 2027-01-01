using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Elements;

namespace OpenPCR.BattleInputs;

/// <summary>Detached Labyrinth mode products, produced before building a battle.</summary>
public sealed class PreparedLabyrinthProducts
{
	public PreparedLabyrinthInputs Runtime { get; }
	public IReadOnlyDictionary<eParamType, long> Reinforcement { get; }
	public IReadOnlyDictionary<eParamType, long> RelicPassive { get; }
	public PreparedLabyrinthProducts(PreparedLabyrinthInputs runtime, IReadOnlyDictionary<eParamType, long> reinforcement, IReadOnlyDictionary<eParamType, long> relicPassive)
	{
		ArgumentNullException.ThrowIfNull(runtime); ArgumentNullException.ThrowIfNull(reinforcement); ArgumentNullException.ThrowIfNull(relicPassive);
		Runtime = runtime;
		Reinforcement = new ReadOnlyDictionary<eParamType, long>(new Dictionary<eParamType, long>(reinforcement));
		RelicPassive = new ReadOnlyDictionary<eParamType, long>(new Dictionary<eParamType, long>(relicPassive));
	}
}
