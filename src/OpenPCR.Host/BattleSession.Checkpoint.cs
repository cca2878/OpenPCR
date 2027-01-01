using global::OpenPCR.Host;
using global::OpenPCR.Runtime.Impl;
#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using OpenPCR.Checkpoint;
using Elements;
using Elements.Battle;

namespace OpenPCR.Host;

public sealed partial class BattleSession
{
	private CheckpointContext checkpoints;
	private readonly List<ICheckpointParticipant> checkpointParticipants = new();
	/// <summary>Register verification/output state before the first capture. External I/O is never rewound.</summary>
	public void AddCheckpointParticipant(ICheckpointParticipant participant)
	{
		RequireAvailable(); ArgumentNullException.ThrowIfNull(participant);
		if (checkpoints != null) throw new InvalidOperationException("Checkpoint participants are frozen after the first capture.");
		checkpointParticipants.Add(participant);
	}
	public OpenPCR.Checkpoint.Checkpoint Capture()
	{
		RequireAvailable(); busy = true;
		try { checkpoints ??= CreateCheckpointContext(); return checkpoints.Capture(); }
		finally { busy = false; }
	}
	public void Restore(OpenPCR.Checkpoint.Checkpoint checkpoint)
	{
		RequireAvailable();
		if (checkpoints == null) throw new ArgumentException("This session has no checkpoints.", nameof(checkpoint));
		checkpoints.Validate(checkpoint); // Invalid handles must not fault a healthy session.
		busy = true;
		try
		{
			// Detach wrappers from the abandoned future. The memento rebinds its original live wrappers.
			SceneScripting.EndSession();
			checkpoints.Restore(checkpoint);
			ClearUbAnchor();
			if (state.UbExploration) SetUbAnchor(checkpoints.Retain(checkpoint));
		}
		catch { faulted = true; throw; }
		finally { busy = false; }
	}
	private CheckpointContext CreateCheckpointContext()
	{
		var context = new CheckpointContext(
			shareType: t => typeof(JsonDocument).IsAssignableFrom(t) || typeof(Microsoft.Data.Sqlite.SqliteConnection).IsAssignableFrom(t) || CheckpointSharing.IsPreparedReadOnly(t),
			supportedType: t => t.Assembly.GetName().Name?.StartsWith("OpenPCR.", StringComparison.Ordinal) == true ||
				t.Assembly == typeof(BattleManager).Assembly || t.Namespace?.StartsWith("System.Collections", StringComparison.Ordinal) == true ||
				t.Namespace?.StartsWith("System.Linq", StringComparison.Ordinal) == true || t.Namespace == "System" || t.Namespace == "System.Text.Json", weakTableKeysAreRoots: false);
		context.KeepConcurrentMapMembership(RuntimeBinding.Get(typeof(CurveScripting), "curves"));
		context.Share(this);
		context.Share(ubBridge);
		// Session-owned, stateless output receivers. Their presentation-only methods
		// never mutate a battle value; reflecting audio fields would initialize unrelated device tables.
		if (soundOwner is not null) context.Share(soundOwner);
		if (blockLayerOwner is not null) context.Share(blockLayerOwner);
		if (progress != null) context.Share(progress);
		context.AddRoot("session.state", state);
		context.AddRoot("session.step", stepFrame);
		context.AddRoot("session.result", readResult);
		context.AddRoot("session.destruction", finishDestruction);
		foreach (var field in CheckpointStatics.Fields()) context.AddStatic(field);
		foreach (var participant in checkpointParticipants) context.AddParticipant(participant);
		return context;
	}
}

/// <summary>Explicit static storage boundary. Closed singleton bases are included, not just open definitions.</summary>
internal static class CheckpointStatics
{
	private const string ExpectedLayout = "A7EE086C587C3396C2156FCBF7592E4475D36A5F1652E379D570D9AC98C4C5C6";
	internal static string LayoutFingerprint => Fingerprint(Candidates());

	// FullName embeds assembly versions in constructed generic arguments, including singleton base types.
	private static string TypeKey(Type type)
	{
		if (type.IsConstructedGenericType)
			return TypeKey(type.GetGenericTypeDefinition()) + "[" + string.Join(",", type.GetGenericArguments().Select(TypeKey)) + "]";
		if (type.HasElementType)
		{
			string element = TypeKey(type.GetElementType());
			if (type.IsByRef) return element + "&";
			if (type.IsPointer) return element + "*";
			if (type.IsSZArray) return element + "[]";
			int rank = type.GetArrayRank();
			return element + (rank == 1 ? "[*]" : "[" + new string(',', rank - 1) + "]");
		}
		return $"{type.FullName} ({type.Assembly.GetName().Name})";
	}
	internal static string Describe(FieldInfo field) =>
		$"{TypeKey(field.DeclaringType)}|{field.Name}|{TypeKey(field.FieldType)}|{Policy(field)}";
	private static string Fingerprint(IEnumerable<FieldInfo> fields) =>
		Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", fields.Select(Describe)))));
	internal static void ValidateInventory(IEnumerable<FieldInfo> fields)
	{
		if (Fingerprint(fields) != ExpectedLayout) throw new InvalidOperationException("Checkpoint static layout changed. Classify the new storage and review the inventory before updating its fingerprint.");
	}
	internal static IEnumerable<FieldInfo> Fields()
	{
		var fields = Candidates().ToArray();
		ValidateInventory(fields);
		return fields.Where(f => Policy(f) == "snapshot");
	}
	internal static IEnumerable<FieldInfo> Candidates()
	{
		var engine = typeof(BattleManager).Assembly;
		var runtime = typeof(ScriptingTime).Assembly;
		var support = typeof(PreparedBattleResultOutput).Assembly;
		var types = new HashSet<Type>();
		foreach (var assembly in new[] { engine, runtime, support, typeof(BattleSession).Assembly, typeof(PreparedParameterProducts).Assembly })
			foreach (var type in assembly.GetTypes())
				for (Type current = type; current != null; current = current.BaseType)
					if (!current.ContainsGenericParameters && current.Assembly == assembly) types.Add(current);
		types.Add(typeof(AnimKitInputs));
		foreach (var type in types.OrderBy(TypeKey, StringComparer.Ordinal))
		{
			if (type.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue; // Static, noncapturing delegate caches.
			foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).OrderBy(f => f.Name, StringComparer.Ordinal))
			{
				if (field.IsLiteral) continue;
				yield return field;
			}
		}
	}
	internal static string Policy(FieldInfo field)
	{
		if (field.DeclaringType.Namespace == "Pcr.Prefab") return "shared-protobuf-schema";
		if (Shared(field)) return "shared-immutable-or-observer";
		if (field.DeclaringType == typeof(PartsBattleSkipAnimation) || field.DeclaringType == typeof(SoundManager)) return "outside-muted-host";
		if (field.DeclaringType == typeof(BattleSession)) return "session-ownership";
		if (field.DeclaringType == typeof(RuntimeMasterData) || field.DeclaringType == typeof(OpenPCR.RuntimeBinding)) return "shared-input-or-reflection-cache";
		if (field.DeclaringType == typeof(SharedBoxes)) return "shared-input-or-reflection-cache"; // Immutable boxed masterdata cells.
		if (field.FieldType == typeof(JsonSerializerOptions)) return "shared-input-or-reflection-cache"; // Locked after first use; holds converter metadata only.
		if (field.DeclaringType == typeof(PreparedStatements)) return "shared-input-or-reflection-cache"; // Read-only statements of the connections, rebound before each use.
		if ((field.DeclaringType == typeof(CommonEffectInputs) && field.Name == "resolved") || field.DeclaringType == typeof(SkillEffectResources)) return "shared-input-or-reflection-cache"; // Immutable per prefab database file and compiled field setters.
		if (field.DeclaringType == typeof(ResourceDatabases) && field.Name is "checkedMasters" or "knownExEquipment") return "shared-input-or-reflection-cache"; // Immutable per masterdata file.
		if (field.DeclaringType == typeof(AnimKitInputs) && field.Name is not ("zeroMixRenderEffects" or "unitAnimations")) return "shared-input-or-reflection-cache"; // Compiled field accessors and stateless render-only timeline singletons.
		if (field.DeclaringType == typeof(PreparedCoroutineDriver) && field.Name == "waitSecondsGetter") return "shared-input-or-reflection-cache"; // Compiled field accessor.
		return "snapshot";
	}
	private static bool Shared(FieldInfo field)
	{
		if (field.DeclaringType == typeof(EngineObjectIdentity)) return true; // Compiled wrapper accessors, no scene state.
		if (field.DeclaringType == typeof(CurveScripting) && field.Name == "nextHandle") return true; // Never reuse finalized handles.
		if (field.DeclaringType == typeof(ScriptingRandom) && field.Name == "Observer") return true;
		if (typeof(MemberInfo).IsAssignableFrom(field.FieldType) || field.FieldType == typeof(Type)) return true;
		return field.IsInitOnly && (field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType == typeof(string));
	}
}
