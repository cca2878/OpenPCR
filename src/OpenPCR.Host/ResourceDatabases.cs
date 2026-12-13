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
	/// <summary>Path, size and write time of the masterdata database, the key of its deployment caches.</summary>
	internal (string Path, long Length, long Written) MasterIdentity { get; }
	public string MasterVersion { get; }
	public string Root { get; }
	public PrefabInputs Prefabs { get; }
	public MasterInputs MasterData { get; }

	internal static bool IsMasterVersion(string? version) => version is { Length: 12 } && version.All(char.IsAsciiDigit);

	internal static string MasterPath(string resourceRoot, string version)
		=> Path.Combine(Path.TrimEndingDirectorySeparator(Path.GetFullPath(resourceRoot)), "masterdata_" + version + ".db");

	internal static string PrefabPath(string resourceRoot, string version)
		=> Path.Combine(Path.TrimEndingDirectorySeparator(Path.GetFullPath(resourceRoot)), "prefab_" + version + ".db");

	public ResourceDatabases(string resourceRoot, string masterVersion)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(resourceRoot);
		if (!IsMasterVersion(masterVersion))
			throw new ArgumentException("Specify the twelve-digit resource deployment version.", nameof(masterVersion));
		Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(resourceRoot)); MasterVersion = masterVersion;
		Master = OpenMaster(Root, masterVersion);
		MasterIdentity = FileIdentity(Master.DataSource);
		try
		{
			Prefab = Open(PrefabPath(Root, masterVersion));
			PrefabIdentity = FileIdentity(Prefab.DataSource);
			try
			{
				RequireMeta("schema_version", "12"); RequireMeta("unity_version", "6000.0.58f2"); RequireMeta("resource_version", masterVersion);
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
	/// <summary>
	/// Opens a deployed database read-only and immutable: a deployment replaces its files and never modifies one that a
	/// session has open, so SQLite skips the file locking and change checks it otherwise repeats for every statement.
	/// </summary>
	internal static SqliteConnection Open(string path)
	{
		if (!File.Exists(path) || new FileInfo(path).Length == 0)
			throw new InvalidDataException("Resource database is missing or empty: " + path);
		RequireRollbackJournal(path);
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder
		{
			DataSource = ImmutableUri(path),
			Mode = SqliteOpenMode.ReadOnly,
			Pooling = false
		}.ToString());
		try { connection.Open(); return connection; }
		catch { connection.Dispose(); throw; }
	}
	/// <summary>An immutable database is read without its write-ahead log, so a WAL database is rejected rather than read partially.</summary>
	private static void RequireRollbackJournal(string path)
	{
		Span<byte> header = stackalloc byte[20];
		using (var file = File.OpenRead(path)) if (file.Read(header) != header.Length) return;
		if (header[..16].SequenceEqual("SQLite format 3\0"u8) && (header[18] == 2 || header[19] == 2))
			throw new InvalidDataException("Resource database uses WAL journaling; checkpoint it and set PRAGMA journal_mode=DELETE: " + path);
	}
	/// <summary>
	/// A SQLite URI filename of this path with an empty authority (file:///abs, file:///C:/abs, file:////server/share),
	/// every byte outside the unreserved set percent-encoded.
	/// </summary>
	internal static string ImmutableUri(string path)
	{
		string full = Path.GetFullPath(path).Replace('\\', '/');
		var uri = new System.Text.StringBuilder(full.StartsWith('/') ? "file://" : "file:///");
		foreach (byte value in System.Text.Encoding.UTF8.GetBytes(full))
		{
			if (char.IsAsciiLetterOrDigit((char)value) || value is (byte)'/' or (byte)'-' or (byte)'_' or (byte)'.' or (byte)'~' or (byte)':') uri.Append((char)value);
			else uri.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
		}
		return uri.Append("?immutable=1").ToString();
	}
	internal static SqliteConnection OpenMaster(string resourceRoot, string masterVersion)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(resourceRoot);
		if (!IsMasterVersion(masterVersion))
			throw new ArgumentException("Specify the twelve-digit resource deployment version.", nameof(masterVersion));
		return OpenMaster(MasterPath(resourceRoot, masterVersion));
	}

	private static readonly HashSet<(string Path, long Length, long Written)> checkedMasters = new();
	/// <summary>
	/// Open a masterdata database and reject one that is not plain SQLite with restored table names. A file that passed
	/// is not checked again: the check is the first statement of a connection and would parse the whole schema.
	/// </summary>
	internal static SqliteConnection OpenMaster(string path)
	{
		var connection = Open(path);
		try
		{
			var identity = FileIdentity(connection.DataSource);
			lock (checkedMasters) if (checkedMasters.Contains(identity)) return connection;
			using var command = connection.CreateCommand();
			command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('unit_data','skill_data','enemy_parameter')";
			if (Convert.ToInt64(command.ExecuteScalar()) != 3)
				throw new InvalidDataException("The masterdata database lacks the tables unit_data, skill_data and enemy_parameter. Supply a database whose table and column names are restored: " + path);
			lock (checkedMasters) checkedMasters.Add(identity);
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
	private static readonly DeploymentCache<int, bool> knownExEquipment = new();
	internal void RequireArenaResources(PreparedArenaRoster roster, PreparedAccountGrowth account)
	{
		var inventory = account.ExtraEquipment.ToDictionary(item => item.SerialId, item => item.EquipmentId);
		bool Known(int equipmentId) => knownExEquipment.GetOrAdd(MasterIdentity, equipmentId, key =>
		{
			using var command = Master.CreateCommand();
			command.CommandText = "SELECT 1 FROM ex_equipment_data WHERE ex_equipment_id=$id";
			command.Parameters.AddWithValue("$id", key);
			return command.ExecuteScalar() is not null;
		});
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
					if (!Known(equipmentId)) throw new InvalidDataException($"{slotName} references unknown ex_equipment_data ID {equipmentId} in {MasterVersion}.");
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
