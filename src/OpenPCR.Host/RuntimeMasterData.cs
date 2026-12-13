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
	private BattleMasterScope? activeScope;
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
	public void LoadBattleTables() => LoadBattleTablesCore(null);
	internal void LoadBattleTables(PreparedBattleInputs input)
	{
		ArgumentNullException.ThrowIfNull(input);
		var scope = BuildScope(input);
		activeScope = scope;
		LoadBattleTablesCore(scope);
	}
	private void LoadBattleTablesCore(BattleMasterScope? scope)
	{
		Load("masterTalent", "talent");
		Load("masterUnitPosAdjustment", "unit_pos_adjustment");
		LoadAttenuations<MasterTpRecoveryAt.TpRecoveryAt>("masterTpRecoveryAt", "tp_recovery_at", value => value.limit_value);
		LoadAttenuations<MasterHpDrainAt.HpDrainAt>("masterHpDrainAt", "hp_drain_at", value => value.limit_value);
		Load("masterContentReleaseData", "content_release_data");
		Load("masterLabyrinthSetting", "labyrinth_setting");
		LoadScoped("masterSkillAction", "skill_action", scope?.ActionIds);
		Load("masterLabyrinthSkillActionReplace", "labyrinth_skill_action_replace");
		LoadScoped("masterSkillData", "skill_data", scope?.SortedSkillIds);
		LoadScoped("masterUnitSkillData", "unit_skill_data", scope?.UnitSkillIds);
		LoadScoped("masterUnitAttackPattern", "unit_attack_pattern", scope?.AttackPatternIds);
		LoadScoped("masterUnitEnemyData", "unit_enemy_data", scope?.UnitIds);
		LoadScoped("masterEnemyParameter", "enemy_parameter", scope?.UnitIds);
		LoadScoped("masterEnemyMParts", "enemy_m_parts", scope?.UnitIds);
		var rf = Load("masterUnitSkillDataRf", "unit_skill_data_rf");
		Load("masterEnemyEnableVoice", "enemy_enable_voice");
		Load("masterEnemyIgnoreSkillRf", "enemy_ignore_skill_rf");
		LoadScoped("masterEnemyTalentWeakness", "enemy_talent_weakness", scope?.UnitIds);
		Load("masterTalentWeakness", "talent_weakness");
		Load("masterResistData", "resist_data");
		Load("masterAilmentData", "ailment_data");
		Load("masterResistVariationData", "resist_variation_data");
		Load("masterExceptEr", "except_er");
		Load("masterPositionSetting", "position_setting");
		Load("masterDodgeTpRecovery", "dodge_tp_recovery");
		Load("masterTalentFormationBonus", "talent_formation_bonus");
		var formation = Load("masterTalentFormationOverwrite", "talent_formation_overwrite");
		GroupContentTarget<MasterTalentFormationOverwrite.TalentFormationOverwrite>(formation, "_dictionaryOfListWithContentTypeAndTargetValue1", scope);
		var extra = Load("masterExtraEffectData", "extra_effect_data");
		GroupContentTarget<MasterExtraEffectData.ExtraEffectData>(extra, "_dictionaryOfListWithContentTypeAndTargetValue1", scope);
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
		if (scope is null)
		{
			Group(voice, "_dictionaryOfListWithUnitId", static (MasterSpBattleVoice.SpBattleVoice row) => row.unit_id, "SELECT unit_id FROM unit_data UNION SELECT unit_id FROM unit_enemy_data UNION SELECT prefab_id FROM unit_enemy_data");
			Group(rf, "_dictionaryOfListWithSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.skill_id, "SELECT skill_id FROM skill_data");
			Group(rf, "_dictionaryOfListWithRfSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.rf_skill_id, "SELECT skill_id FROM skill_data");
			Group(talent, "_dictionaryOfListWithUnitId", static (MasterUnitTalent.UnitTalent row) => row.unit_id, "SELECT unit_id FROM unit_data UNION SELECT unit_id FROM unit_enemy_data UNION SELECT enemy_id FROM enemy_parameter");
		}
		else
		{
			var voiceKeys = new HashSet<int>(scope.UnitIds);
			foreach (int uid in scope.UnitIds)
				if (Manager.masterUnitData.Get(uid) is { } u && u.PrefabId != 0) voiceKeys.Add(u.PrefabId);
			GroupScoped(voice, "_dictionaryOfListWithUnitId", static (MasterSpBattleVoice.SpBattleVoice row) => row.unit_id, voiceKeys);
			GroupScoped(rf, "_dictionaryOfListWithSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.skill_id, scope.SkillIds);
			GroupScoped(rf, "_dictionaryOfListWithRfSkillId", static (MasterUnitSkillDataRf.UnitSkillDataRf row) => row.rf_skill_id, scope.SkillIds);
			GroupScoped(talent, "_dictionaryOfListWithUnitId", static (MasterUnitTalent.UnitTalent row) => row.unit_id, scope.UnitIds);
		}
	}
	public void LoadLabyrinthRelicTables()
	{
		Load("masterLabyrinthRelicEffectGroup", "labyrinth_relic_effect_group");
		Load("masterLabyrinthRelicEffect", "labyrinth_relic_effect");
		var skill = Load("masterRelicSkillExecTime", "relic_skill_exec_time", "id");
		var action = Load("masterRelicActionExecTime", "relic_action_exec_time", "id");
		if (activeScope is { } scope)
		{
			GroupScoped(skill, "_dictionaryOfListWithSkillId", static (MasterRelicSkillExecTime.RelicSkillExecTime row) => row.skill_id, scope.SkillIds);
			GroupScoped(action, "_dictionaryOfListWithActionId", static (MasterRelicActionExecTime.RelicActionExecTime row) => row.action_id, scope.ActionIds);
		}
		else
		{
			Group(skill, "_dictionaryOfListWithSkillId", static (MasterRelicSkillExecTime.RelicSkillExecTime row) => row.skill_id, "SELECT skill_id FROM skill_data");
			Group(action, "_dictionaryOfListWithActionId", static (MasterRelicActionExecTime.RelicActionExecTime row) => row.action_id, "SELECT action_id FROM skill_action");
		}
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
	private interface ITableRows
	{
		void Populate(IDictionary destination);
		void PopulateSelected(IDictionary destination, IReadOnlyCollection<int> keys);
	}
	private sealed class TableRows<TKey, TRow> : ITableRows where TKey : notnull
	{
		private readonly (TKey Key, object Source)[] rows;
		private readonly Dictionary<TKey, object>? byKey;
		private readonly Func<object, TRow> create;
		public TableRows((TKey Key, object Source)[] rows, Func<object, TRow> create, bool indexByKey)
		{
			this.rows = rows; this.create = create;
			if (indexByKey)
			{
				byKey = new Dictionary<TKey, object>(rows.Length);
				for (int i = 0; i < rows.Length; i++) byKey.Add(rows[i].Key, rows[i].Source);
			}
		}
		public void Populate(IDictionary destination)
		{
			var target = (Dictionary<TKey, TRow>)destination;
			target.EnsureCapacity(rows.Length);
			for (int i = 0; i < rows.Length; i++)
			{
				var entry = rows[i];
				target.Add(entry.Key, create(entry.Source));
			}
		}
		public void PopulateSelected(IDictionary destination, IReadOnlyCollection<int> keys)
		{
			if (typeof(TKey) != typeof(int) || byKey is null) throw new InvalidOperationException("Scoped population requires an int-indexed table.");
			var target = (Dictionary<int, TRow>)(object)destination;
			var index = (Dictionary<int, object>)(object)byKey;
			target.EnsureCapacity(keys.Count);
			foreach (int key in keys)
				if (index.TryGetValue(key, out var source)) target.Add(key, create(source));
		}
	}

	private static readonly DeploymentCache<(string Property, string Table, string? Order), ITableRows> tableRows = new();
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type KeyType, Type RowType), Func<List<(object Key, object Source)>, Func<object, object>, bool, ITableRows>> tableRowBuilders = new();
	private static readonly MethodInfo buildTableRowsMethod = typeof(RuntimeMasterData).GetMethod(nameof(BuildTypedTableRows), BindingFlags.Static | BindingFlags.NonPublic)!;

	private static ITableRows BuildTypedTableRows<TKey, TRow>(List<(object Key, object Source)> source, Func<object, object> create, bool indexByKey) where TKey : notnull
	{
		var typed = new (TKey Key, object Source)[source.Count];
		for (int i = 0; i < source.Count; i++) typed[i] = ((TKey)source[i].Key, source[i].Source);
		return new TableRows<TKey, TRow>(typed, item => (TRow)create(item), indexByKey);
	}
	private static ITableRows CreateTableRows(Type keyType, Type rowType, List<(object Key, object Source)> source, Func<object, object> create, bool indexByKey)
	{
		var builder = tableRowBuilders.GetOrAdd((keyType, rowType), static pair =>
			(Func<List<(object Key, object Source)>, Func<object, object>, bool, ITableRows>)buildTableRowsMethod
				.MakeGenericMethod(pair.KeyType, pair.RowType)
				.CreateDelegate(typeof(Func<List<(object Key, object Source)>, Func<object, object>, bool, ITableRows>)));
		return builder(source, create, indexByKey);
	}

	internal object Load(string property, string table, string? order = null)
		=> LoadCore(property, table, order, null);
	private object LoadScoped(string property, string table, IReadOnlyCollection<int>? selectedKeys)
		=> LoadCore(property, table, null, selectedKeys);
	private object LoadCore(string property, string table, string? order, IReadOnlyCollection<int>? selectedKeys)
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
			var inputs = ReadTableRows(table, order, types[0], types[1], selectedKeys is null ? cache : null);
			loaded = selectedKeys is null;
			return inputs;
		});
		if (!loaded)
		{
			if (selectedKeys is not null) rows.PopulateSelected(cache, selectedKeys);
			else rows.Populate(cache);
		}
		type.GetField("_strictPrimaryKeyDictionary", RuntimeBinding.Members)?.SetValue(master, cache);
		return master;
	}

	private ITableRows ReadTableRows(string table, string? order, Type keyType, Type rowType, IDictionary? firstTable)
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
				if (firstTable is not null) firstTable.Add(key, CreateClanRow(source));
				rows.Add((key, source));
			}
			return CreateTableRows(keyType, rowType, rows, CreateClanRow, indexByKey: false);
		}

		var create = factories.GetOrAdd(constructor, CompileFactory);
		// These two large tables consist solely of scalar assignments. Keep their detached initial values.
		// Replay the other constructors, including SkillData.SetUp, in table order under the active manager.
		bool scalar = rowType == typeof(MasterEnemyParameter.EnemyParameter) || rowType == typeof(MasterSkillAction.SkillAction);
		bool indexByKey = keyType == typeof(int) && table is "skill_action" or "skill_data" or "unit_skill_data" or "unit_attack_pattern" or "unit_enemy_data" or "enemy_parameter" or "enemy_m_parts" or "enemy_talent_weakness";
		while (reader.Read())
		{
			var values = arguments();
			object key = values[0]!;
			if (keyType == typeof(ulong))
				key = unchecked(Convert.ToUInt32(values[0], CultureInfo.InvariantCulture) | ((ulong)Convert.ToUInt32(values[1], CultureInfo.InvariantCulture) << 32));
			if (scalar)
			{
				var row = create(values);
				if (firstTable is not null) firstTable.Add(key, row);
				rows.Add((key, RuntimeBinding.ShallowClone(row)));
			}
			else
			{
				if (firstTable is not null) firstTable.Add(key, create(values));
				for (int i = 0; i < values.Length; i++) values[i] = SharedBoxes.Share(values[i]);
				rows.Add((key, values));
			}
		}
		return CreateTableRows(keyType, rowType, rows, scalar ? RuntimeBinding.ShallowClone : source => create((object?[])source), indexByKey);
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

	private ITableRows ReadUnitMetadata()
	{
		var rows = new List<(int Key, object Source)>();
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
		return new TableRows<int, MasterUnitData.UnitData>(rows.ToArray(), static source => (MasterUnitData.UnitData)RuntimeBinding.ShallowClone(source), indexByKey: false);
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
	private void GroupContentTarget<TRow>(object master, string field, BattleMasterScope? scope) where TRow : class
	{
		var groups = (Dictionary<ulong, List<TRow>>)RuntimeBinding.Get(master, field)!;
		if (scope is null)
		{
			var ids = Keys("SELECT unit_id FROM unit_data UNION SELECT enemy_id FROM enemy_parameter");
			groups.EnsureCapacity(2 * ids.Length);
			foreach (int id in ids)
			{
				ulong target = (ulong)(uint)id << 32;
				groups.Add(target | 9u, new List<TRow>());
				groups.Add(target | 32u, new List<TRow>());
			}
		}
		foreach (TRow row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int category = (int)RuntimeBinding.Get(row, "_content_type")!;
			int target = (int)RuntimeBinding.Get(row, "_target_value_1")!;
			ulong key = unchecked((uint)category | ((ulong)(uint)target << 32));
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
		if (scope is not null)
		{
			uint cat = unchecked((uint)scope.Category);
			bool extraCategory = scope.Category is not (9 or 32);
			foreach (int id in scope.UnitIds)
			{
				ulong target = (ulong)(uint)id << 32;
				groups.TryAdd(target | 9u, new List<TRow>());
				groups.TryAdd(target | 32u, new List<TRow>());
				if (extraCategory) groups.TryAdd(target | cat, new List<TRow>());
			}
			groups.TryAdd(cat, new List<TRow>());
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
	private static void GroupScoped<TRow>(object master, string field, Func<TRow, int> groupKey, IReadOnlyCollection<int> scopedKeys)
	{
		var groups = (Dictionary<int, List<TRow>>)RuntimeBinding.Get(master, field)!;
		foreach (TRow row in ((IDictionary)RuntimeBinding.Get(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int key = groupKey(row);
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
		groups.TryAdd(0, new List<TRow>());
		foreach (int key in scopedKeys) groups.TryAdd(key, new List<TRow>());
	}

	private sealed record BattleMasterScope(int Category, HashSet<int> UnitIds, HashSet<int> UnitSkillIds, HashSet<int> SkillIds, int[] SortedSkillIds, HashSet<int> ActionIds, HashSet<int> AttackPatternIds);
	private sealed record MasterClosureGraph(
		Dictionary<int, int> EnemyUnitId,
		Dictionary<int, int[]> EnemyParts,
		Dictionary<int, int> ConversionByOriginal,
		Dictionary<int, int> OriginalByConversion,
		Dictionary<(int ContentType, int Target1), int[]> ExtraEffectEnemies,
		Dictionary<int, int[]> UnitSkills,
		Dictionary<int, int[]> UnitAttackPatterns,
		HashSet<int> AllAttackPatternIds,
		Dictionary<int, int[]> SkillRfForward,
		Dictionary<int, int[]> SkillRfReverse,
		Dictionary<int, int[]> SkillActions,
		Dictionary<int, (int Type, int D1, int D2, int D3)> ActionRefs,
		Dictionary<int, (int Skill1, int Skill2)> ExEquipmentSkills);
	private sealed record LabyrinthClosureGraph(
		Dictionary<int, int> LabyrinthEnemyUnitId,
		int[] RelicActiveSkillIds,
		Dictionary<int, (int Type, int D1, int D2, int D3)> ReplaceActionRefs);
	private static readonly DeploymentCache<byte, MasterClosureGraph> closureGraphs = new();
	private static readonly DeploymentCache<byte, LabyrinthClosureGraph> labyrinthClosureGraphs = new();

	private MasterClosureGraph ClosureGraph() => closureGraphs.GetOrAdd(identity, 0, _ =>
	{
		var enemyUnitId = new Dictionary<int, int>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT enemy_id, unit_id FROM enemy_parameter";
			using var reader = cmd.ExecuteReader();
			while (reader.Read()) enemyUnitId[reader.GetInt32(0)] = reader.GetInt32(1);
		}
		var enemyParts = new Dictionary<int, int[]>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT enemy_id, child_enemy_parameter_1, child_enemy_parameter_2, child_enemy_parameter_3, child_enemy_parameter_4, child_enemy_parameter_5 FROM enemy_m_parts";
			using var reader = cmd.ExecuteReader();
			var scratch = new List<int>(5);
			while (reader.Read())
			{
				scratch.Clear();
				for (int i = 1; i <= 5; i++) { int c = reader.GetInt32(i); if (c != 0) scratch.Add(c); }
				if (scratch.Count > 0) enemyParts[reader.GetInt32(0)] = scratch.ToArray();
			}
		}
		var convByOrig = new Dictionary<int, int>();
		var origByConv = new Dictionary<int, int>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT original_unit_id, unit_id FROM unit_conversion";
			using var reader = cmd.ExecuteReader();
			while (reader.Read()) { int orig = reader.GetInt32(0), conv = reader.GetInt32(1); convByOrig[orig] = conv; origByConv[conv] = orig; }
		}
		var extraEnemies = new Dictionary<(int, int), List<int>>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT content_type, target_value_1, enemy_id_1, enemy_id_2, enemy_id_3, enemy_id_4, enemy_id_5 FROM extra_effect_data";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				var key = (reader.GetInt32(0), reader.GetInt32(1));
				for (int i = 2; i <= 6; i++)
				{
					int eid = reader.GetInt32(i);
					if (eid == 0) continue;
					if (!extraEnemies.TryGetValue(key, out var list)) extraEnemies.Add(key, list = new List<int>());
					list.Add(eid);
				}
			}
		}
		var unitSkills = new Dictionary<int, int[]>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT unit_id, union_burst, union_burst_evolution, main_skill_1, main_skill_2, main_skill_3, main_skill_4, main_skill_5, main_skill_6, main_skill_7, main_skill_8, main_skill_9, main_skill_10, main_skill_evolution_1, main_skill_evolution_2, ex_skill_1, ex_skill_evolution_1, ex_skill_2, ex_skill_evolution_2, ex_skill_3, ex_skill_evolution_3, ex_skill_4, ex_skill_evolution_4, ex_skill_5, ex_skill_evolution_5, sp_union_burst, sp_skill_1, sp_skill_2, sp_skill_3, sp_skill_4, sp_skill_5, sp_skill_evolution_1, sp_skill_evolution_2 FROM unit_skill_data";
			using var reader = cmd.ExecuteReader();
			var scratch = new List<int>(32);
			while (reader.Read())
			{
				scratch.Clear();
				for (int i = 1; i < reader.FieldCount; i++) { int s = reader.GetInt32(i); if (s != 0) scratch.Add(s); }
				if (scratch.Count > 0) unitSkills[reader.GetInt32(0)] = scratch.ToArray();
			}
		}
		var unitPatsTemp = new Dictionary<int, List<int>>();
		var allPatterns = new HashSet<int>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT unit_id, pattern_id FROM unit_attack_pattern";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int uid = reader.GetInt32(0), pid = reader.GetInt32(1);
				allPatterns.Add(pid);
				if (!unitPatsTemp.TryGetValue(uid, out var list)) unitPatsTemp.Add(uid, list = new List<int>());
				list.Add(pid);
			}
		}
		var rfFwd = new Dictionary<int, List<int>>();
		var rfRev = new Dictionary<int, List<int>>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT skill_id, rf_skill_id FROM unit_skill_data_rf";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int s = reader.GetInt32(0), rf = reader.GetInt32(1);
				if (!rfFwd.TryGetValue(s, out var fl)) rfFwd.Add(s, fl = new List<int>());
				fl.Add(rf);
				if (!rfRev.TryGetValue(rf, out var rl)) rfRev.Add(rf, rl = new List<int>());
				rl.Add(s);
			}
		}
		var skillActions = new Dictionary<int, int[]>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT skill_id, action_1, action_2, action_3, action_4, action_5, action_6, action_7, action_8, action_9, action_10, depend_action_1, depend_action_2, depend_action_3, depend_action_4, depend_action_5, depend_action_6, depend_action_7, depend_action_8, depend_action_9, depend_action_10 FROM skill_data";
			using var reader = cmd.ExecuteReader();
			var scratch = new List<int>(20);
			while (reader.Read())
			{
				scratch.Clear();
				for (int i = 1; i < reader.FieldCount; i++) { int a = reader.GetInt32(i); if (a != 0) scratch.Add(a); }
				skillActions[reader.GetInt32(0)] = scratch.Count == 0 ? Array.Empty<int>() : scratch.ToArray();
			}
		}
		var actionRefs = new Dictionary<int, (int, int, int, int)>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT action_id, action_type, action_detail_1, action_detail_2, action_detail_3 FROM skill_action";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int type = reader.GetInt32(1), d1 = reader.GetInt32(2), d2 = reader.GetInt32(3), d3 = reader.GetInt32(4);
				if (type == 15 || d1 >= 100000 || d2 >= 100000 || d3 >= 100000)
					actionRefs[reader.GetInt32(0)] = (type, d1, d2, d3);
			}
		}
		var exEquipSkills = new Dictionary<int, (int, int)>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT ex_equipment_id, passive_skill_id_1, passive_skill_id_2 FROM ex_equipment_data";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int s1 = reader.GetInt32(1), s2 = reader.GetInt32(2);
				if (s1 != 0 || s2 != 0) exEquipSkills[reader.GetInt32(0)] = (s1, s2);
			}
		}
		return new(
			enemyUnitId,
			enemyParts,
			convByOrig,
			origByConv,
			extraEnemies.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
			unitSkills,
			unitPatsTemp.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
			allPatterns,
			rfFwd.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
			rfRev.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
			skillActions,
			actionRefs,
			exEquipSkills);
	});

	private LabyrinthClosureGraph LabyrinthClosure() => labyrinthClosureGraphs.GetOrAdd(identity, 0, _ =>
	{
		var labEnemyUnitId = new Dictionary<int, int>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT enemy_id, unit_id FROM labyrinth_enemy_parameter";
			using var reader = cmd.ExecuteReader();
			while (reader.Read()) labEnemyUnitId[reader.GetInt32(0)] = reader.GetInt32(1);
		}
		var relicSkills = new HashSet<int>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT effect_value_1 FROM labyrinth_relic_effect WHERE effect_type = 1 AND effect_value_1 != 0";
			using var reader = cmd.ExecuteReader();
			while (reader.Read()) relicSkills.Add(reader.GetInt32(0));
		}
		var replaceRefs = new Dictionary<int, (int, int, int, int)>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT action_id, action_type, action_detail_1, action_detail_2, action_detail_3 FROM labyrinth_skill_action_replace";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int type = reader.GetInt32(1), d1 = reader.GetInt32(2), d2 = reader.GetInt32(3), d3 = reader.GetInt32(4);
				if (type == 15 || d1 >= 100000 || d2 >= 100000 || d3 >= 100000)
					replaceRefs[reader.GetInt32(0)] = (type, d1, d2, d3);
			}
		}
		return new(labEnemyUnitId, relicSkills.ToArray(), replaceRefs);
	});

	private BattleMasterScope BuildScope(PreparedBattleInputs input)
	{
		var graph = ClosureGraph();
		var labyrinth = input.Labyrinth;
		var labGraph = labyrinth is not null ? LabyrinthClosure() : null;
		var definition = input.Definition;
		var products = input.Products;
		int category = definition.Scene.Category;

		var unitIds = new HashSet<int>();
		var unitSkillIds = new HashSet<int>();
		var skillIds = new HashSet<int>();
		var actionIds = new HashSet<int>();
		var patternIds = new HashSet<int>();
		var unitQueue = new Queue<int>();
		var skillQueue = new Queue<int>();
		var actionQueue = new Queue<int>();

		void AddUnit(int id)
		{
			if (id > 0 && unitIds.Add(id)) { unitSkillIds.Add(id); unitQueue.Enqueue(id); }
		}
		void AddRosterUnit(int id)
		{
			if (id <= 0) return;
			unitSkillIds.Add(id);
			if (graph.ConversionByOriginal.TryGetValue(id, out int conv)) unitSkillIds.Add(conv);
			if (graph.OriginalByConversion.TryGetValue(id, out int orig)) unitSkillIds.Add(orig);
			if (graph.EnemyUnitId.TryGetValue(id, out int resId)) unitSkillIds.Add(resId);
			if (labGraph is not null && labGraph.LabyrinthEnemyUnitId.TryGetValue(id, out int labResId)) unitSkillIds.Add(labResId);
		}
		void AddSkill(int id)
		{
			if (id > 0 && skillIds.Add(id)) skillQueue.Enqueue(id);
		}
		void AddAction(int id)
		{
			if (id > 0 && actionIds.Add(id)) actionQueue.Enqueue(id);
		}
		void AddExEquip(int equipId)
		{
			if (equipId > 0 && graph.ExEquipmentSkills.TryGetValue(equipId, out var skills))
			{
				AddSkill(skills.Skill1); AddSkill(skills.Skill2);
			}
		}
		void AddUnitData(UnitData? data)
		{
			if (data is null) return;
			AddUnit(data.Id);
			if (data.UnionBurst is not null) foreach (var s in data.UnionBurst) AddSkill(s.SkillId);
			if (data.MainSkill is not null) foreach (var s in data.MainSkill) AddSkill(s.SkillId);
			if (data.ExSkill is not null) foreach (var s in data.ExSkill) AddSkill(s.SkillId);
			if (data.FreeSkill is not null) foreach (var s in data.FreeSkill) AddSkill(s.SkillId);
			if (data.ExEquipSlot is not null) foreach (var slot in data.ExEquipSlot) AddExEquip(slot.ExEquipmentId);
			if (data.CbExEquipSlot is not null) foreach (var slot in data.CbExEquipSlot) AddExEquip(slot.ExEquipmentId);
		}

		foreach (int id in definition.Party) AddUnit(id);
		foreach (int id in definition.Scene.EnemyIds) AddUnit(id);
		foreach (var unit in products.Owned) { AddUnitData(unit.Unique); AddUnitData(unit.Limited); }
		if (products.Support is { } support) { AddUnitData(support.Unique); AddUnitData(support.Limited); }
		foreach (var unit in products.Enemies) { AddUnitData(unit.Unique); AddUnitData(unit.Limited); }
		foreach (var limited in products.Limited) { AddUnit(limited.UniqueId); AddUnitData(limited.Data); }
		foreach (int id in products.Parameters.ResourceUnitIds) AddUnit(id);
		foreach (var ex in products.Account.ExtraEquipment) AddExEquip(ex.EquipmentId);
		if (products.Arena is { } arena)
		{
			foreach (var u in arena.Attackers) { AddUnit(u.BattleUnitId); AddUnitData(u.Unique); }
			foreach (var u in arena.Defenders) { AddUnit(u.BattleUnitId); AddUnitData(u.Unique); }
		}
		if (labyrinth is not null)
		{
			AddUnit(770999901);
			foreach (int id in labyrinth.Mode.DifficultyEnemies) AddUnit(id);
			foreach (var u in labyrinth.Units) AddRosterUnit(u.Unique.Id);
			if (labyrinth.AccountUnits is not null)
				foreach (var u in labyrinth.AccountUnits) AddRosterUnit(u.Unique.Id);
			if (graph.ExtraEffectEnemies.TryGetValue((category, labyrinth.QuestId), out var qEnemies))
				foreach (int id in qEnemies) AddUnit(id);
			foreach (int id in labGraph!.RelicActiveSkillIds) AddSkill(id);
		}

		void InspectActionRef((int Type, int D1, int D2, int D3) r)
		{
			if (r.Type == 15 && r.D2 > 0) AddUnit(r.D2);
			CheckDetail(r.D1); CheckDetail(r.D2); CheckDetail(r.D3);
		}
		void CheckDetail(int d)
		{
			if (d < 100000) return;
			if (graph.AllAttackPatternIds.Contains(d)) patternIds.Add(d);
			if (graph.SkillActions.ContainsKey(d)) AddSkill(d);
			if (graph.ActionRefs.ContainsKey(d)) AddAction(d);
		}

		while (unitQueue.Count > 0 || skillQueue.Count > 0 || actionQueue.Count > 0)
		{
			while (unitQueue.Count > 0)
			{
				int uid = unitQueue.Dequeue();
				if (graph.ConversionByOriginal.TryGetValue(uid, out int conv)) AddUnit(conv);
				if (graph.OriginalByConversion.TryGetValue(uid, out int orig)) AddUnit(orig);
				if (graph.EnemyUnitId.TryGetValue(uid, out int resId)) AddUnit(resId);
				if (labGraph is not null && labGraph.LabyrinthEnemyUnitId.TryGetValue(uid, out int labResId)) AddUnit(labResId);
				if (graph.EnemyParts.TryGetValue(uid, out var parts))
					for (int i = 0; i < parts.Length; i++) AddUnit(parts[i]);
				if (graph.ExtraEffectEnemies.TryGetValue((9, uid), out var clanExtra))
					for (int i = 0; i < clanExtra.Length; i++) AddUnit(clanExtra[i]);
				if (graph.ExtraEffectEnemies.TryGetValue((32, uid), out var trialExtra))
					for (int i = 0; i < trialExtra.Length; i++) AddUnit(trialExtra[i]);
				if (category is not (9 or 32) && graph.ExtraEffectEnemies.TryGetValue((category, uid), out var catExtra))
					for (int i = 0; i < catExtra.Length; i++) AddUnit(catExtra[i]);
				if (graph.UnitSkills.TryGetValue(uid, out var uskills))
					for (int i = 0; i < uskills.Length; i++) AddSkill(uskills[i]);
				if (graph.UnitAttackPatterns.TryGetValue(uid, out var pats))
					for (int i = 0; i < pats.Length; i++) patternIds.Add(pats[i]);
			}
			while (skillQueue.Count > 0)
			{
				int sid = skillQueue.Dequeue();
				if (graph.SkillRfForward.TryGetValue(sid, out var fwd))
					for (int i = 0; i < fwd.Length; i++) AddSkill(fwd[i]);
				if (graph.SkillRfReverse.TryGetValue(sid, out var rev))
					for (int i = 0; i < rev.Length; i++) AddSkill(rev[i]);
				if (graph.SkillActions.TryGetValue(sid, out var acts))
					for (int i = 0; i < acts.Length; i++) AddAction(acts[i]);
			}
			while (actionQueue.Count > 0)
			{
				int aid = actionQueue.Dequeue();
				if (graph.ActionRefs.TryGetValue(aid, out var r)) InspectActionRef(r);
				if (labGraph is not null && labGraph.ReplaceActionRefs.TryGetValue(aid, out var lr)) InspectActionRef(lr);
			}
		}

		var sortedSkillIds = skillIds.ToArray();
		Array.Sort(sortedSkillIds);
		return new(category, unitIds, unitSkillIds, skillIds, sortedSkillIds, actionIds, patternIds);
	}
	public void Dispose()
	{
		if (Manager.masterEnemyParameter is { } enemyTable) PreparedEnemyLookupInputs.Release(enemyTable);
		if (ReferenceEquals(ManagerSingleton<MasterDataManager>.Instance, Manager)) Manager.DestroyInstance();
	}
}
