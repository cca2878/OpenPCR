using global::OpenPCR.Runtime.Api;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Elements;
using Microsoft.Data.Sqlite;
using Pcr.Prefab;

namespace OpenPCR.Host;

/// <summary>Serialized attack inputs, before game code expands/sorts combo execution times.</summary>
internal sealed record AttackPrefabInput(int PrefabId, bool UseDefaultDelay, ActionParameterOnPrefabDetail Detail)
{
	public void Bind(UnitActionController target)
	{
		ArgumentNullException.ThrowIfNull(target);
		target.AttackDetail = Detail; target.UseDefaultDelay = UseDefaultDelay;
	}
}

/// <summary>One protobuf-tree query per prefab. Cache serialized bytes; each LoadAttack gets fresh mutable objects.</summary>
internal sealed class PrefabInputs
{
	private readonly SqliteConnection database;
	private readonly Dictionary<int, byte[]> trees = new();
	internal PrefabInputs(SqliteConnection database) { this.database = database; }
	public bool HasTree(int prefabId)
	{
		if (trees.ContainsKey(prefabId)) return true;
		var command = PreparedStatements.Get(database, "SELECT 1 FROM unit_prefab WHERE prefab_id=$id", ("$id", SqliteType.Integer));
		command.Parameters["$id"].Value = prefabId;
		return command.ExecuteScalar() != null;
	}
	public UnitPrefab ReadTree(int prefabId)
	{
		if (!trees.TryGetValue(prefabId, out var bytes))
		{
			var command = PreparedStatements.Get(database, "SELECT tree FROM unit_prefab WHERE prefab_id=$id", ("$id", SqliteType.Integer));
			command.Parameters["$id"].Value = prefabId;
			bytes = command.ExecuteScalar() as byte[] ?? throw new InvalidDataException("Missing unit_prefab for prefab_id=" + prefabId);
			var parsed = UnitPrefab.Parser.ParseFrom(bytes);
			if (parsed.FormatVersion != 1) throw new InvalidDataException("Unsupported UnitPrefab payload format_version for " + prefabId + "; re-extract unit_prefab with the matching manifest (expected 1).");
			if (parsed.PrefabId != prefabId || parsed.UnityVersion != "6000.0.58f2")
				throw new InvalidDataException("Prefab identity or source disagrees: " + prefabId);
			trees.Add(prefabId, bytes);
			return parsed;
		}
		return UnitPrefab.Parser.ParseFrom(bytes);
	}
	public AttackPrefabInput LoadAttack(int prefabId)
	{
		var slots = ReadTree(prefabId).Slots.Where(s => s.SlotName == SlotName.AttackDetail && s.Ordinal == -1).ToArray();
		if (slots.Length != 1 || !slots[0].HasUseDefaultDelay || slots[0].DirectDetails.Count != 1)
			throw new InvalidDataException("Prefab requires exactly one authored AttackDetail and UseDefaultDelay: " + prefabId);
		var source = slots[0].DirectDetails[0];
		if (!source.EffectsExtracted || source.ActionEffects.Count != 0 || source.ActionSubEffects.Count != 0)
			throw new NotSupportedException("AttackDetail effects require their own resource binding; they cannot become empty lists.");
		var detail = new ActionParameterOnPrefabDetail { Visible = source.Visible, ActionId = source.ActionId };
		foreach (var item in source.ExecTimes)
			detail.ExecTimeForPrefab.Add(new ActionExecTime
			{
				Time = item.Time,
				DamageNumType = (eDamageEffectType)item.DamageNumType,
				Weight = item.Weight,
				DamageNumScale = item.DamageNumScale
			});
		foreach (var item in source.ExecTimeCombos)
		{
			detail.ExecTimeCombo.Add(new ActionExecTimeCombo
			{
				StartTime = item.StartTime,
				OffsetTime = item.OffsetTime,
				Weight = item.Weight,
				Count = item.Count,
				InterporationType = (Elements.Battle.Core.eComboInterporationType)item.InterpolationType,
				// The deployed extractor intentionally omits empty curves. Python exposes an empty
				// message for an absent field; generated C# exposes null. Preserve that transport rule.
				Curve = LoadCurve(item.Curve ?? new Curve())
			});
		}
		return new AttackPrefabInput(prefabId, slots[0].UseDefaultDelay, detail);
	}
	public static AnimationCurve LoadCurve(Curve source)
	{
		ArgumentNullException.ThrowIfNull(source);
		// Extractor omits empty curves; their missing envelope does not affect the native constant-zero evaluator.
		if (source.Keys.Count != 0 && (source.PreInfinity != 2 || source.PostInfinity != 2))
			throw new NotSupportedException("Nonempty resource curve is outside verified ClampForever modes.");
		var keys = new Keyframe[source.Keys.Count];
		for (int i = 0; i < keys.Length; i++)
		{
			var key = source.Keys[i];
			if (key.WeightedMode != 0) throw new NotSupportedException("Weighted resource curve requires a separately verified evaluator.");
			// Target's referenced Keyframe API exposes the four-argument unweighted constructor.
			// Authored weights remain in ReadTree; native unweighted evaluation does not consume them.
			keys[i] = new Keyframe(key.Time, key.Value, key.InSlope, key.OutSlope);
		}
		return new AnimationCurve(keys);
	}
}
