using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Elements;
using Elements.Data;
using Microsoft.Data.Sqlite;

namespace OpenPCR.Host;

/// <summary>Read-only deployment rows feed the mirror's real ORM instances and caches.</summary>
internal sealed class RuntimeMasterData : IDisposable
{
	private readonly SqliteConnection database;
	private readonly (string Path, long Length, long Written) identity;
	// Manager's product database initialization is an InputBoundary. The host supplies every used table below.
	public MasterDataManager Manager { get; } = (MasterDataManager)RuntimeHelpers.GetUninitializedObject(typeof(MasterDataManager));
	public RuntimeMasterData(ResourceDatabases resources)
	{
		database = resources.Master;
		var file = new FileInfo(database.DataSource);
		identity = (file.FullName, file.Length, file.LastWriteTimeUtc.Ticks);
		if (ManagerSingleton<MasterDataManager>.Instance is not null) throw new InvalidOperationException("A masterdata runtime is already active.");
		RuntimeBinding.Instance(typeof(ManagerSingleton<>), typeof(MasterDataManager), Manager);
	}
	public void LoadBattleTables()
	{
		Load("masterTalent", "talent");
		Load("masterUnitPosAdjustment", "unit_pos_adjustment");
		LoadAttenuations<MasterTpRecoveryAt.TpRecoveryAt>("masterTpRecoveryAt", "tp_recovery_at", value => value.limit_value);
		LoadAttenuations<MasterHpDrainAt.HpDrainAt>("masterHpDrainAt", "hp_drain_at", value => value.limit_value);
		Load("masterContentReleaseData", "content_release_data");
		Load("masterLabyrinthSetting", "labyrinth_setting");
		Load("masterSkillAction", "skill_action");
		Load("masterLabyrinthSkillActionReplace", "labyrinth_skill_action_replace");
		Load("masterSkillData", "skill_data");
		Load("masterUnitSkillData", "unit_skill_data");
		Load("masterUnitAttackPattern", "unit_attack_pattern");
		Load("masterUnitEnemyData", "unit_enemy_data");
		Load("masterEnemyParameter", "enemy_parameter");
		Load("masterEnemyMParts", "enemy_m_parts");
		var rf = Load("masterUnitSkillDataRf", "unit_skill_data_rf");
		Load("masterEnemyEnableVoice", "enemy_enable_voice");
		Load("masterEnemyIgnoreSkillRf", "enemy_ignore_skill_rf");
		Load("masterEnemyTalentWeakness", "enemy_talent_weakness");
		Load("masterTalentWeakness", "talent_weakness");
		Load("masterResistData", "resist_data");
		Load("masterAilmentData", "ailment_data");
		Load("masterResistVariationData", "resist_variation_data");
		Load("masterExceptEr", "except_er");
		Load("masterPositionSetting", "position_setting");
		Load("masterDodgeTpRecovery", "dodge_tp_recovery");
		Load("masterTalentFormationBonus", "talent_formation_bonus");
		var formation = Load("masterTalentFormationOverwrite", "talent_formation_overwrite");
		GroupContentTarget<MasterTalentFormationOverwrite.TalentFormationOverwrite>(formation, "_dictionaryOfListWithContentTypeAndTargetValue1");
		var extra = Load("masterExtraEffectData", "extra_effect_data");
		GroupContentTarget<MasterExtraEffectData.ExtraEffectData>(extra, "_dictionaryOfListWithContentTypeAndTargetValue1");
		var clanMap = Load("masterClanBattle2MapData", "clan_battle_2_map_data", "id");
		Group(clanMap, "_dictionaryOfListWithClanBattleId", static (MasterClanBattle2MapData.ClanBattle2MapData row) => row.clan_battle_id, "SELECT DISTINCT clan_battle_id FROM clan_battle_2_map_data");
		Load("masterExEquipmentData", "ex_equipment_data");
		Load("masterEReduction", "e_reduction");
		var voice = Load("masterSpBattleVoice", "sp_battle_voice");
		Load("masterUnitRoleData", "unit_role_data");
		Load("masterSpskillLvInitializeData", "spskill_lv_initialize_data");
		var talent = Load("masterUnitTalent", "unit_talent", "talent_id");
		var conversion = Load("masterUnitConversion", "unit_conversion");
		Index(conversion, "_dictionaryOfOrmWithUnitId", "_unit_id");
		LoadUnitMetadata();
		Group(voice, "_dictionaryOfListWithUnitId", static (MasterSpBattleVoice.SpBattleVoice row) => row.unit_id, "SELECT unit_id FROM unit_data UNION SELECT unit_id FROM unit_enemy_data UNION SELECT prefab_id FROM unit_enemy_data");
		Group(rf, "_dictionaryOfListWithSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.skill_id, "SELECT skill_id FROM skill_data");
		Group(rf, "_dictionaryOfListWithRfSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.rf_skill_id, "SELECT skill_id FROM skill_data");
		Group(talent, "_dictionaryOfListWithUnitId", static (MasterUnitTalent.UnitTalent row) => row.unit_id, "SELECT unit_id FROM unit_data UNION SELECT unit_id FROM unit_enemy_data UNION SELECT enemy_id FROM enemy_parameter");
	}
	public void LoadLabyrinthRelicTables()
	{
		Load("masterLabyrinthRelicEffectGroup", "labyrinth_relic_effect_group");
		Load("masterLabyrinthRelicEffect", "labyrinth_relic_effect");
		var skill = Load("masterRelicSkillExecTime", "relic_skill_exec_time", "id");
		var action = Load("masterRelicActionExecTime", "relic_action_exec_time", "id");
		Group(skill, "_dictionaryOfListWithSkillId", static (MasterRelicSkillExecTime.RelicSkillExecTime row) => row.skill_id, "SELECT skill_id FROM skill_data");
		Group(action, "_dictionaryOfListWithActionId", static (MasterRelicActionExecTime.RelicActionExecTime row) => row.action_id, "SELECT action_id FROM skill_action");
	}
	public void PrepareLabyrinthQuestLookups(int category, int questId)
	{
		if (category is not (59 or 60) || questId <= 0) throw new ArgumentException("Explicit Labyrinth category and quest required.");
		foreach (object master in new object[] { Manager.masterTalentFormationOverwrite, Manager.masterExtraEffectData })
		{
			var groups = (IDictionary)RuntimeBinding.Get(master, "_dictionaryOfListWithContentTypeAndTargetValue1")!;
			var list = (IList)Activator.CreateInstance(groups.GetType().GetGenericArguments()[1])!;
			// Both complete tables were loaded from this deployment; absence is now an explicit query result.
			foreach (object row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
				if ((int)RuntimeBinding.Get(row, "_content_type")! == category && (int)RuntimeBinding.Get(row, "_target_value_1")! == questId) list.Add(row);
			groups[unchecked((uint)category | ((ulong)(uint)questId << 32))] = list;
		}
	}
	private void LoadAttenuations<T>(string property, string table, Func<T, int> limit)
	{
		var master = Load(property, table);
		var cache = (IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!;
		var values = cache.Values.Cast<T>().ToList();
		values.Sort((left, right) => limit(left).CompareTo(limit(right)));
		if (values.Count == 0) throw new InvalidDataException("Empty attenuation table: " + table);
		RuntimeBinding.Set(master, "Attenuations", values);
	}
	private static readonly string[] ClanMapColumns = { "clan_battle_id", "lap_num_from", "lap_num_to", "aura_effect", "phase" };
	private static readonly string[] ClanMapFields = ClanMapColumns.Select(name => "_" + name).ToArray();
	private static MasterClanBattle2MapData.ClanBattle2MapData PrepareClanMap(int[] values, int[] bossIds)
	{
		// Named deployed input projection; full product row constructor remains an explicit boundary.
		var row = (MasterClanBattle2MapData.ClanBattle2MapData)RuntimeHelpers.GetUninitializedObject(typeof(MasterClanBattle2MapData.ClanBattle2MapData));
		for (int index = 0; index < ClanMapColumns.Length; index++)
			RuntimeBinding.Set(row, ClanMapFields[index], (global::System.Int32)values[index]);
		RuntimeBinding.Set(row, "BossIds", bossIds);
		return row;
	}

	internal static string Column(string name) => string.Concat(name.Select(character => char.IsUpper(character) ? "_" + char.ToLowerInvariant(character) : character.ToString())).TrimStart('_');
	internal int[] EnemyPartLookupIds(IEnumerable<int> parentIds)
	{
		ArgumentNullException.ThrowIfNull(parentIds);
		var table = Manager.masterEnemyMParts ?? throw new InvalidOperationException("Enemy part table must be loaded before preparing part lookups.");
		return parentIds.Distinct().Select(table.Get).OfType<MasterEnemyMParts.EnemyMParts>()
			.SelectMany(parts => Enumerable.Range(1, 5).Select(parts.GetChildUnitId)).Where(id => id != 0).Distinct().ToArray();
	}
	public void PrepareEnemyLookupMisses(IEnumerable<int> ids, bool allowLabyrinth = false)
	{
		// Exact Native fallback order, including Sekai's different key. Dedicated Labyrinth rows
		// are projected only when the caller explicitly enables that input scope.
		var resolved = new Dictionary<int, Func<object?>>();
		var requested = ids.Distinct().ToArray();
		foreach (int id in requested)
		{
			if (RuntimeBinding.Call(Manager.masterEnemyParameter, "Get", id) is not null) continue;
			foreach (string name in new[] { "event", "tower", "sekai", "shiori", "sre", "talent_quest", "abyss", "acn", "mirage", "seven", "labyrinth", "mre" })
			{
				if (!enemyRowPresence.GetOrAdd((identity, name, id), _ =>
				{
					using var command = database.CreateCommand();
					command.CommandText = "SELECT COUNT(*) FROM " + name + "_enemy_parameter WHERE " + (name == "sekai" ? "sekai_enemy_id" : "enemy_id") + "=$id";
					command.Parameters.AddWithValue("$id", id);
					return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture) != 0;
				})) continue;
				if (name != "labyrinth" || !allowLabyrinth) throw new NotSupportedException("Enemy lookup requires mode-specific row conversion: " + name + "/" + id);
				var constructor = typeof(MasterEnemyParameter.EnemyParameter).GetConstructors().Single();
				// The constructor arguments come from the deployed file; every session constructs its own row from them.
				var rowArguments = labyrinthEnemyArguments.GetOrAdd((identity, id), _ =>
				{
					using var select = database.CreateCommand();
					select.CommandText = "SELECT * FROM labyrinth_enemy_parameter WHERE enemy_id=$id";
					select.Parameters.AddWithValue("$id", id);
					using var reader = select.ExecuteReader();
					var arguments = ReadArguments("labyrinth_enemy_parameter", constructor, reader);
					if (!reader.Read()) throw new InvalidDataException("Labyrinth enemy row disappeared: " + id);
					return arguments();
				});
				resolved.Add(id, () => constructor.Invoke(rowArguments));
				break;
			}
			if (!resolved.ContainsKey(id)) resolved.Add(id, () => null);
		}
		PreparedEnemyLookupInputs.BindFactories(Manager.masterEnemyParameter, resolved);
		if (allowLabyrinth && Manager.masterUnitTalent is { } talent)
		{
			var groups = (Dictionary<int, List<MasterUnitTalent.UnitTalent>>)RuntimeBinding.Get(talent, "_dictionaryOfListWithUnitId")!;
			var rows = ((IDictionary)RuntimeBinding.Get(talent, "_lazyPrimaryKeyDictionary")!).Values.Cast<MasterUnitTalent.UnitTalent>().ToArray();
			foreach (int id in requested)
				if (!groups.ContainsKey(id)) groups.Add(id, rows.Where(row => row.unit_id == id).OrderBy(row => row.talent_id).ToList());
		}
	}
	// Only deployment inputs are retained. Every primary and secondary lookup exposes this manager's rows.
	private sealed record TableRows((object Key, object Source)[] Rows, Func<object, object> Create)
	{
		public void Populate(IDictionary destination)
		{
			destination.GetType().GetMethod("EnsureCapacity")!.Invoke(destination, new object[] { Rows.Length });
			foreach (var (key, source) in Rows) destination.Add(key, Create(source));
		}
	}

	private static readonly DeploymentCache<(string Property, string Table, string? Order), TableRows> tableRows = new();

	internal object Load(string property, string table, string? order = null)
	{
		var type = typeof(MasterDataManager).GetProperty(property)!.PropertyType;
		var master = type.GetConstructors().Single().Invoke(new object?[] { null });
		RuntimeBinding.Set(Manager, property, master);
		var cacheField = type.GetField("_lazyPrimaryKeyDictionary", RuntimeBinding.Members) ?? throw new MissingFieldException(type.FullName, "_lazyPrimaryKeyDictionary");
		var cache = (IDictionary)cacheField.GetValue(master)!;
		var types = cacheField.FieldType.GetGenericArguments();
		bool loaded = false;
		var rows = tableRows.GetOrAdd(identity, (property, table, order), _ =>
		{
			var inputs = ReadTableRows(table, order, types[0], types[1], cache);
			loaded = true;
			return inputs;
		});
		if (!loaded) rows.Populate(cache);
		type.GetField("_strictPrimaryKeyDictionary", RuntimeBinding.Members)?.SetValue(master, cache);
		return master;
	}

	private TableRows ReadTableRows(string table, string? order, Type keyType, Type rowType, IDictionary firstTable)
	{
		var constructor = rowType.GetConstructors().Where(item => item.GetParameters().All(parameter => parameter.ParameterType.IsPrimitive || parameter.ParameterType == typeof(string)))
			.OrderByDescending(item => item.GetParameters().Length).FirstOrDefault()
			?? throw new InvalidDataException("No row input constructor: " + rowType.FullName);
		using var command = Select(table, order);
		using var reader = command.ExecuteReader();
		var arguments = ReadArguments(table, constructor, reader);
		var rows = new List<(object Key, object Source)>();
		if (table == "clan_battle_2_map_data")
		{
			var columns = ClanMapColumns.Select(reader.GetOrdinal).ToArray();
			var bosses = Enumerable.Range(1, 5).Select(index => reader.GetOrdinal("boss_id_" + index)).ToArray();
			static object CreateClanRow(object source)
			{
				var (values, bossIds) = ((int[], int[]))source;
				return PrepareClanMap(values, (int[])bossIds.Clone());
			}
			while (reader.Read())
			{
				object key = arguments()[0]!;
				var source = (columns.Select(reader.GetInt32).ToArray(), bosses.Select(reader.GetInt32).ToArray());
				firstTable.Add(key, CreateClanRow(source));
				rows.Add((key, source));
			}
			return new(rows.ToArray(), CreateClanRow);
		}

		var create = factories.GetOrAdd(constructor, CompileFactory);
		// These two large tables consist solely of scalar assignments. Keep their detached initial values.
		// Replay the other constructors, including SkillData.SetUp, in table order under the active manager.
		bool scalar = rowType == typeof(MasterEnemyParameter.EnemyParameter) || rowType == typeof(MasterSkillAction.SkillAction);
		while (reader.Read())
		{
			var values = arguments();
			object key = values[0]!;
			if (keyType == typeof(ulong))
				key = unchecked(Convert.ToUInt32(values[0], CultureInfo.InvariantCulture) | ((ulong)Convert.ToUInt32(values[1], CultureInfo.InvariantCulture) << 32));
			var row = create(values);
			firstTable.Add(key, row);
			if (!scalar)
				for (int i = 0; i < values.Length; i++) values[i] = SharedBoxes.Share(values[i]);
			rows.Add((key, scalar ? RuntimeBinding.ShallowClone(row) : values));
		}
		return new(rows.ToArray(), scalar ? RuntimeBinding.ShallowClone : source => create((object?[])source));
	}

	private static readonly System.Collections.Concurrent.ConcurrentDictionary<ConstructorInfo, Func<object?[], object>> factories = new();

	private SqliteCommand Select(string table, string? order)
	{
		var command = database.CreateCommand();
		command.CommandText = "SELECT * FROM \"" + table + "\"" + (order is null ? "" : " ORDER BY \"" + order + "\"");
		return command;
	}

	/// <summary>Maps constructor parameters to columns once; the returned reader converts the current row.</summary>
	private static Func<object?[]> ReadArguments(string table, ConstructorInfo rowConstructor, SqliteDataReader reader)
	{
		var columns = Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, ordinal => ordinal, StringComparer.Ordinal);
		var parameters = rowConstructor.GetParameters();
		var names = parameters.Select(parameter => ConstructorColumn(table, parameter.Name!, columns)).ToArray();
		foreach (string name in names) if (!columns.ContainsKey(name)) throw new InvalidDataException(table + " missing required constructor column " + name);
		var ordinals = names.Select(name => columns[name]).ToArray();
		return () =>
		{
			var arguments = new object?[parameters.Length];
			for (int index = 0; index < parameters.Length; index++)
			{
				var parameter = parameters[index]; int ordinal = ordinals[index];
				arguments[index] = parameter.Name == "nameIsNull" ? reader.IsDBNull(ordinal) :
					Convert.ChangeType(reader.IsDBNull(ordinal) ? parameter.ParameterType == typeof(string) ? "" : 0 : reader.GetValue(ordinal), parameter.ParameterType, CultureInfo.InvariantCulture);
			}
			return arguments;
		};
	}

	private static Func<object?[], object> CompileFactory(ConstructorInfo constructor)
	{
		var arguments = System.Linq.Expressions.Expression.Parameter(typeof(object?[]));
		var values = constructor.GetParameters().Select((parameter, index) => (System.Linq.Expressions.Expression)System.Linq.Expressions.Expression.Convert(
			System.Linq.Expressions.Expression.ArrayIndex(arguments, System.Linq.Expressions.Expression.Constant(index)), parameter.ParameterType));
		var body = System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.New(constructor, values), typeof(object));
		return System.Linq.Expressions.Expression.Lambda<Func<object?[], object>>(body, arguments).Compile();
	}

	private static string ConstructorColumn(string table, string name, IReadOnlyDictionary<string, int> columns)
	{
		if (name == "nameIsNull") return "name";
		if (columns.ContainsKey(name)) return name;
		if (table == "e_reduction" && (name.StartsWith("Threshold", StringComparison.Ordinal) || name.StartsWith("Value", StringComparison.Ordinal))) return Column(name[..^1]) + "_" + name[^1];
		if (table == "ex_equipment_data")
		{
			string? special = name switch
			{
				"DefaultCritical" => "default_physical_critical",
				"MaxCritical" => "max_physical_critical",
				"DefaultPenetrate" => "default_physical_penetrate",
				"MaxPenetrate" => "max_physical_penetrate",
				"Skill1" => "passive_skill_id_1",
				"Skill2" => "passive_skill_id_2",
				"SkillPower" => "passive_skill_power",
				_ => null
			};
			if (special is not null) return special;
		}
		return Column(name);
	}

	private void LoadUnitMetadata()
	{
		var master = new MasterUnitData(null);
		RuntimeBinding.Set(Manager, "masterUnitData", master);
		var rows = (IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!;
		tableRows.GetOrAdd(identity, ("masterUnitData", "unit_data", null), _ => ReadUnitMetadata()).Populate(rows);
		// Native MasterUnitEnemyData.WholeWarmUp projects this session's enemy rows into the same cache.
		foreach (var enemy in ((IDictionary)RuntimeBinding.Get(Manager.masterUnitEnemyData, "_strictPrimaryKeyDictionary")!).Values.Cast<MasterUnitEnemyData.UnitEnemyData>())
		{
			var row = new MasterUnitData.UnitData(enemy);
			rows.Add((int)row.UnitId, row);
		}
		RuntimeBinding.Set(master, "_strictPrimaryKeyDictionary", rows);
	}

	private TableRows ReadUnitMetadata()
	{
		var rows = new List<(object Key, object Source)>();
		var fields = typeof(MasterUnitData.UnitData).GetFields(RuntimeBinding.Members).Where(field => !field.IsStatic).ToArray();
		using var command = database.CreateCommand(); command.CommandText = "SELECT * FROM unit_data";
		using var reader = command.ExecuteReader();
		while (reader.Read())
		{
			var row = (MasterUnitData.UnitData)RuntimeHelpers.GetUninitializedObject(typeof(MasterUnitData.UnitData));
			foreach (var field in fields)
			{
				// This slot is assigned by the enemy-data constructor, not by the unit_data ORM.
				if (field.Name == "<VisualChangeFlag>k__BackingField") continue;
				string column = field.Name switch
				{
					"_AtkCastTime" => "normal_atk_cast_time",
					"_CutIn1" => "cutin_1",
					"_CutIn2" => "cutin_2",
					"<VisualChangeFlag>k__BackingField" => "visual_change_flag",
					_ => Column(field.Name)
				};
				field.SetValue(row, Wrap(reader[column], field.FieldType));
			}
			rows.Add((reader.GetInt32(reader.GetOrdinal("unit_id")), row));
		}
		// UnitData's mapped fields are numbers and immutable strings.
		return new(rows.ToArray(), RuntimeBinding.ShallowClone);
	}
	internal static object Wrap(object value, Type type)
	{
		if (type.IsEnum) return Enum.ToObject(type, value);
		if (type.IsPrimitive || type == typeof(string)) return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
		var conversion = type.GetMethods(BindingFlags.Public | BindingFlags.Static).Single(method => method.Name == "op_Implicit" && method.ReturnType == type);
		return conversion.Invoke(null, new[] { Convert.ChangeType(value, conversion.GetParameters()[0].ParameterType, CultureInfo.InvariantCulture) })!;
	}
	// Enemy-row presence comes from the same read-only deployed file and is shared per process.
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<((string, long, long), string, int), bool> enemyRowPresence = new();
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<((string, long, long), int), object?[]> labyrinthEnemyArguments = new();
	private static readonly DeploymentCache<string, int[]> groupKeys = new();
	private int[] Keys(string sql) => groupKeys.GetOrAdd(identity, sql, _ =>
	{
		using var command = database.CreateCommand(); command.CommandText = sql;
		using var reader = command.ExecuteReader(); var keys = new List<int>();
		while (reader.Read()) keys.Add(reader.GetInt32(0));
		return keys.ToArray();
	});
	private void GroupContentTarget<TRow>(object master, string field) where TRow : class
	{
		var groups = (Dictionary<ulong, List<TRow>>)RuntimeBinding.Get(master, field)!;
		var ids = Keys("SELECT unit_id FROM unit_data UNION SELECT enemy_id FROM enemy_parameter");
		groups.EnsureCapacity(2 * ids.Length);
		foreach (int id in ids)
		{
			ulong target = (ulong)(uint)id << 32;
			groups.Add(target | 9u, new List<TRow>());
			groups.Add(target | 32u, new List<TRow>());
		}
		foreach (TRow row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int category = (int)RuntimeBinding.Get(row, "_content_type")!;
			int target = (int)RuntimeBinding.Get(row, "_target_value_1")!;
			ulong key = unchecked((uint)category | ((ulong)(uint)target << 32));
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
	}
	// Unique secondary-key cache (the Native _SelectWith* single-row query); absent keys stay misses.
	private static void Index(object master, string field, string column)
	{
		var index = (IDictionary)RuntimeBinding.Get(master, field)!;
		foreach (object row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
			index.Add((int)(global::System.Int32)RuntimeBinding.Get(row, column)!, row);
	}
	private void Group<TRow>(object master, string field, Func<TRow, int> groupKey, string keySql)
	{
		var groups = (Dictionary<int, List<TRow>>)RuntimeBinding.Get(master, field)!;
		var keys = Keys(keySql);
		groups.EnsureCapacity(keys.Length + 1);
		foreach (int key in keys) groups.Add(key, new List<TRow>());
		groups.TryAdd(0, new List<TRow>());
		foreach (TRow row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int key = groupKey(row);
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
	}
	public void Dispose()
	{
		if (Manager.masterEnemyParameter is { } enemyTable) PreparedEnemyLookupInputs.Release(enemyTable);
		if (ReferenceEquals(ManagerSingleton<MasterDataManager>.Instance, Manager)) Manager.DestroyInstance();
	}
}
