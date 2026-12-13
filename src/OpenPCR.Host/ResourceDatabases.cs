using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace OpenPCR.Host;

/// <summary>Explicit deployment root. Databases are supplied manually; no search or automatic refresh.</summary>
internal sealed class ResourceDatabases : IDisposable
{
	internal SqliteConnection Master { get; }
	internal SqliteConnection Prefab { get; }
	/// <summary>Path, size and write time of the prefab database, the key of its deployment caches.</summary>
	internal (string Path, long Length, long Written) PrefabIdentity { get; }
	public string MasterVersion { get; }
	public string Root { get; }
	public PrefabInputs Prefabs { get; }
	public MasterInputs MasterData { get; }

	internal static bool IsMasterVersion(string? version) => version is { Length: 12 } && version.All(char.IsAsciiDigit);

	public ResourceDatabases(string resourceRoot, string masterVersion)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(resourceRoot);
		if (!IsMasterVersion(masterVersion))
			throw new ArgumentException("Specify the twelve-digit masterdata deployment version.", nameof(masterVersion));
		Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(resourceRoot)); MasterVersion = masterVersion;
		Master = OpenMaster(Root, masterVersion);
		try
		{
			Prefab = Open(Path.Combine(Root, "prefab", "unit_prefab_native.sqlite3"));
			PrefabIdentity = FileIdentity(Prefab.DataSource);
			try
			{
				RequireMeta("schema_version", "11"); RequireMeta("unity_version", "6000.0.58f2");
				Prefabs = new PrefabInputs(Prefab); MasterData = new MasterInputs(Master);
			}
			catch { Prefab.Dispose(); throw; }
		}
		catch { Master.Dispose(); throw; }
	}

	internal static (string Path, long Length, long Written) FileIdentity(string path)
	{
		var file = new FileInfo(path);
		return (file.FullName, file.Length, file.LastWriteTimeUtc.Ticks);
	}
	internal static SqliteConnection Open(string path)
	{
		if (!File.Exists(path) || new FileInfo(path).Length == 0)
			throw new InvalidDataException("Resource database is missing or empty: " + path);
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder
		{
			DataSource = path,
			Mode = SqliteOpenMode.ReadOnly,
			Pooling = false
		}.ToString());
		try { connection.Open(); return connection; }
		catch { connection.Dispose(); throw; }
	}
	internal static SqliteConnection OpenMaster(string resourceRoot, string masterVersion)
		=> OpenMaster(Path.Combine(resourceRoot, "masterdata", masterVersion + "_unhashed.db"));

	/// <summary>Open a masterdata database and reject one that is not plain SQLite with restored table names.</summary>
	internal static SqliteConnection OpenMaster(string path)
	{
		var connection = Open(path);
		try
		{
			using var command = connection.CreateCommand();
			command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('unit_data','skill_data','enemy_parameter')";
			if (Convert.ToInt64(command.ExecuteScalar()) != 3)
				throw new InvalidDataException("The masterdata database lacks the tables unit_data, skill_data and enemy_parameter. Supply a database whose table and column names are restored: " + path);
			return connection;
		}
		catch (SqliteException exception)
		{
			connection.Dispose();
			throw new InvalidDataException("The masterdata file is not a plain SQLite database (" + exception.Message + "): " + path, exception);
		}
		catch { connection.Dispose(); throw; }
	}
	/// <summary>
	/// Session creation reads the unit prefab of every player, support and enemy of the scene. Preparation reports a
	/// prefab database without one, so a request does not validate against a deployment that cannot start it.
	/// </summary>
	internal void RequireUnitPrefabs(PreparedBattleProducts products)
	{
		IEnumerable<OpenPCR.BattleInputs.PreparedUnit> units = products.Support is null ? products.Owned : products.Owned.Append(products.Support);
		foreach (var unit in units.Concat(products.Enemies))
			if (!Prefabs.HasTree(unit.PrefabId))
				throw new InvalidDataException("The prefab database has no unit prefab " + unit.PrefabId + ", which unit " + (int)unit.Unique.Id + " needs. Sync it to a resource version that provides this unit.");
	}
	internal void RequireArenaResources(PreparedArenaRoster roster, PreparedAccountGrowth account)
	{
		var inventory = account.ExtraEquipment.ToDictionary(item => item.SerialId, item => item.EquipmentId);
		using var command = Master.CreateCommand();
		command.CommandText = "SELECT 1 FROM ex_equipment_data WHERE ex_equipment_id=$id";
		var id = command.Parameters.Add("$id", SqliteType.Integer);
		void CheckSide(IReadOnlyList<PreparedArenaUnit> units, bool attacker)
		{
			string side = attacker ? "attacker" : "defender";
			foreach (var unit in units)
			{
				if (!Prefabs.HasTree(unit.PrefabId)) throw new InvalidDataException($"Missing arena {side} unit {unit.Unique.Id} prefab {unit.PrefabId}.");
				var slots = unit.Unique.ExEquipSlot;
				if (slots is null) continue;
				if (slots.Count is not (0 or 3)) throw new InvalidDataException($"Invalid arena {side} unit {unit.Unique.Id} EX slots.");
				for (int i = 0; i < slots.Count; i++)
				{
					var slot = slots[i];
					string slotName = $"Arena {side} unit {unit.Unique.Id} EX slot {i + 1}";
					if (slot is null) throw new InvalidDataException($"{slotName} is null.");
					int equipmentId = slot.ExEquipmentId;
					if (slot.SerialId != 0 && (!attacker || !inventory.TryGetValue(slot.SerialId, out equipmentId)))
						throw new InvalidDataException($"{slotName} has unresolved serial {slot.SerialId}.");
					if (equipmentId == 0 && slot.SerialId == 0) continue;
					id.Value = equipmentId;
					if (command.ExecuteScalar() is null) throw new InvalidDataException($"{slotName} references unknown ex_equipment_data ID {equipmentId} in {MasterVersion}.");
				}
			}
		}
		CheckSide(roster.Attackers, true);
		CheckSide(roster.Defenders, false);
	}
	private void RequireMeta(string key, string expected)
	{
		using var command = Prefab.CreateCommand();
		command.CommandText = "SELECT value FROM prefab_meta WHERE key=$key";
		command.Parameters.AddWithValue("$key", key);
		if (command.ExecuteScalar() is not string actual || actual != expected)
			throw new InvalidDataException("Unsupported prefab " + key + "; expected " + expected + ".");
	}
	public void Dispose() { Prefab.Dispose(); Master.Dispose(); }
}
