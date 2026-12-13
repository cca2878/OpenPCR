using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using Microsoft.Data.Sqlite;
using Pcr.Prefab;

namespace OpenPCR.Host;

/// <summary>
/// The unit prefab closures of one battle (<c>unit_prefab_closure</c>, Schema/prefab_closure.proto) and its logic bone names:
/// the union of the closures of every prefab the battle's units, enemies and summons can load. Skeletons keep bone
/// timelines only for these names, so the set is fixed before the first skeleton is built. Every bone name a battle reader
/// can receive passes <see cref="RequireLogicBone"/>, and a prefab loaded outside the set must not bring new names.
/// </summary>
internal sealed class BattlePrefabs
{
	private readonly SqliteConnection database;
	private readonly Dictionary<int, PrefabClosure?> closures = new();
	private readonly Dictionary<int, Dictionary<long, ClosureEffect>> treeEffects = new();
	private readonly HashSet<string> names = new(StringComparer.Ordinal);
	public IReadOnlySet<string> LogicBoneNames => names;

	private BattlePrefabs(SqliteConnection database) => this.database = database;

	/// <summary>The battle of these unit IDs (players, enemies and summon definitions, as the master lookups resolve them).</summary>
	public static BattlePrefabs ForUnits(ResourceDatabases databases, RuntimeMasterData master, IEnumerable<int> unitIds)
	{
		var prefabs = new SortedSet<int>();
		foreach (int id in unitIds.Distinct())
		{
			// UnitParameter.MasterData and the summon loader read the resource unit's row; rarity 6 battles load the conversion unit.
			int resource = UnitUtility.GetUnitResourceId(id);
			if (master.Manager.masterUnitData.Get(resource) is { } row) prefabs.Add(row.PrefabId);
			if (master.Manager.masterUnitConversion?.Get(resource) is { } conversion && master.Manager.masterUnitData.Get((int)conversion.unit_id) is { } converted) prefabs.Add(converted.PrefabId);
		}
		return ForPrefabs(databases.Prefab, prefabs);
	}

	/// <summary>The battle of these unit prefab IDs.</summary>
	public static BattlePrefabs ForPrefabs(SqliteConnection database, IEnumerable<int> prefabIds)
	{
		var battle = new BattlePrefabs(database);
		battle.Read(prefabIds.Distinct().ToArray());
		foreach (var closure in battle.closures.Values) if (closure is not null) battle.names.UnionWith(closure.BoneNames);
		return battle;
	}

	/// <summary>Every deployed prefab: the bone names of all closures. For inputs checked outside a battle.</summary>
	public static BattlePrefabs All(ResourceDatabases databases)
	{
		using var command = databases.Prefab.CreateCommand(); command.CommandText = "SELECT prefab_id FROM unit_prefab_closure";
		var ids = new List<int>(); using (var reader = command.ExecuteReader()) while (reader.Read()) ids.Add(reader.GetInt32(0));
		var battle = ForPrefabs(databases.Prefab, ids);
		if (battle.names.Count == 0) throw new InvalidDataException("Prefab closures have a zero bone name denominator.");
		return battle;
	}

	/// <summary>Reads the closures of these prefabs in one query; a prefab without a row is recorded as having none.</summary>
	private void Read(IReadOnlyCollection<int> prefabIds)
	{
		if (prefabIds.Count == 0) return;
		foreach (int id in prefabIds) closures[id] = null;
		using var command = database.CreateCommand();
		command.CommandText = "SELECT prefab_id, closure FROM unit_prefab_closure WHERE prefab_id IN (" + string.Join(",", prefabIds.Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture))) + ")";
		using var reader = command.ExecuteReader();
		while (reader.Read())
		{
			var closure = PrefabClosure.Parser.ParseFrom((byte[])reader.GetValue(1));
			if (closure.FormatVersion != 1) throw new InvalidDataException("Unsupported prefab closure format version: " + closure.FormatVersion);
			closures[reader.GetInt32(0)] = closure;
		}
	}

	/// <summary>A unit prefab the battle loads. One outside the battle's set is accepted only when its bone names are already kept.</summary>
	public void Admit(int prefabId)
	{
		if (closures.ContainsKey(prefabId)) return;
		Read(new[] { prefabId });
		var closure = closures[prefabId] ?? throw new InvalidDataException("Missing prefab closure for prefab_id=" + prefabId);
		var missing = closure.BoneNames.Where(name => !names.Contains(name)).ToArray();
		if (missing.Length != 0) throw new InvalidDataException($"Prefab {prefabId} is outside the battle's prefab set and reads bones the battle's skeletons do not keep: {string.Join(", ", missing)}");
	}

	/// <summary>How the extractor resolved an effect pointer of this prefab's tree.</summary>
	public ClosureEffect TreeEffect(int prefabId, long pathId)
	{
		if (!treeEffects.TryGetValue(prefabId, out var effects))
		{
			if (!closures.TryGetValue(prefabId, out var closure)) throw new InvalidOperationException("Prefab " + prefabId + " was not admitted to the battle.");
			if (closure is null) throw new InvalidDataException("Missing prefab closure for prefab_id=" + prefabId);
			effects = new Dictionary<long, ClosureEffect>();
			foreach (var effect in closure.Effects) if (effect.Reference == EffectReference.Global) effects.TryAdd(effect.PathId, effect);
			treeEffects.Add(prefabId, effects);
		}
		return effects.TryGetValue(pathId, out var found) ? found : throw new InvalidDataException($"Effect {pathId} is outside the closure of prefab {prefabId}.");
	}

	/// <summary>Binding guard: a bone name outside the battle's set would reach a reader whose bone timelines were stripped.</summary>
	public string RequireLogicBone(string name) => name.Length == 0 || names.Contains(name) ? name : throw new InvalidDataException("Bone name outside the battle's logic bone set: " + name);
}
