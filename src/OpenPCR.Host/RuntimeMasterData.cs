using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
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
	public void LoadBattleTables() => LoadBattleTablesCore(null, null);
	internal void LoadBattleTables(PreparedBattleInputs input)
	{
		ArgumentNullException.ThrowIfNull(input);
		var scope = BuildScope(input);
		activeScope = scope;
		LoadBattleTablesCore(scope, input.ClanMap);
	}
	private void LoadBattleTablesCore(BattleMasterScope? scope, ClanBattleMap? explicitClanMap)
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
		var formation = LoadScoped("masterTalentFormationOverwrite", "talent_formation_overwrite", scope?.FormationOverwriteIds);
		GroupContentTarget<MasterTalentFormationOverwrite.TalentFormationOverwrite>(formation, "_dictionaryOfListWithContentTypeAndTargetValue1", scope);
		var extra = LoadScoped("masterExtraEffectData", "extra_effect_data", scope?.ExtraEffectIds);
		GroupContentTarget<MasterExtraEffectData.ExtraEffectData>(extra, "_dictionaryOfListWithContentTypeAndTargetValue1", scope);
		var clanMap = (MasterClanBattle2MapData)Load("masterClanBattle2MapData", "clan_battle_2_map_data", "id");
		if (explicitClanMap is not null) ApplyClanMap(clanMap, explicitClanMap);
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
		ulong key = unchecked((uint)category | ((ulong)(uint)questId << 32));
		PrepareContentTargetLookup<MasterTalentFormationOverwrite.TalentFormationOverwrite>(Manager.masterTalentFormationOverwrite, "masterTalentFormationOverwrite", "talent_formation_overwrite", category, questId, key);
		PrepareContentTargetLookup<MasterExtraEffectData.ExtraEffectData>(Manager.masterExtraEffectData, "masterExtraEffectData", "extra_effect_data", category, questId, key);
	}
	private void PrepareContentTargetLookup<TRow>(object master, string property, string table, int category, int questId, ulong key) where TRow : class
	{
		var binding = GetTableBinding(property);
		var cache = (Dictionary<int, TRow>)binding.GetLazyCache(master);
		if (activeScope is not null)
		{
			var graph = ClosureGraph();
			var index = table == "talent_formation_overwrite" ? graph.TalentFormationOverwriteIds : graph.ExtraEffectDataIds;
			if (index.TryGetValue(key, out var rowIds) && tableRows.TryGet(identity, (property, table, null), out var stored))
			{
				List<int>? missing = null;
				for (int i = 0; i < rowIds.Length; i++)
				{
					if (!cache.ContainsKey(rowIds[i])) (missing ??= new List<int>()).Add(rowIds[i]);
				}
				if (missing is not null) stored.PopulateSelected(cache, missing);
			}
		}
		var groups = (Dictionary<ulong, List<TRow>>)GetFieldValue(master, "_dictionaryOfListWithContentTypeAndTargetValue1")!;
		var (getContentType, getTarget1) = GetContentTargetGetters(typeof(TRow));
		var list = new List<TRow>();
		foreach (var row in cache.Values)
			if (getContentType(row) == category && getTarget1(row) == questId) list.Add(row);
		groups[key] = list;
	}
	private void LoadAttenuations<T>(string property, string table, Func<T, int> limit)
	{
		var master = Load(property, table);
		var cache = GetTableBinding(property).GetLazyCache(master);
		var values = new List<T>(cache.Count);
		foreach (T item in cache.Values) values.Add(item);
		values.Sort((left, right) => limit(left).CompareTo(limit(right)));
		if (values.Count == 0) throw new InvalidDataException("Empty attenuation table: " + table);
		RuntimeBinding.Set(master, "Attenuations", values);
	}
	private static readonly string[] ClanMapColumns = { "clan_battle_id", "lap_num_from", "lap_num_to", "aura_effect", "phase" };
	private static readonly string[] ClanMapFields = ClanMapColumns.Select(name => "_" + name).ToArray();
	private static readonly Action<MasterClanBattle2MapData.ClanBattle2MapData, int[], int[]> clanMapSetter = CompileClanMapSetter();
	private static Action<MasterClanBattle2MapData.ClanBattle2MapData, int[], int[]> CompileClanMapSetter()
	{
		var row = Expression.Parameter(typeof(MasterClanBattle2MapData.ClanBattle2MapData));
		var values = Expression.Parameter(typeof(int[]));
		var bossIds = Expression.Parameter(typeof(int[]));
		var statements = new List<Expression>(ClanMapFields.Length + 1);
		for (int i = 0; i < ClanMapFields.Length; i++)
		{
			var field = typeof(MasterClanBattle2MapData.ClanBattle2MapData).GetField(ClanMapFields[i], RuntimeBinding.Members)
				?? throw new MissingFieldException(typeof(MasterClanBattle2MapData.ClanBattle2MapData).FullName, ClanMapFields[i]);
			Expression val = Expression.ArrayIndex(values, Expression.Constant(i));
			if (field.FieldType != typeof(int)) val = Expression.Convert(val, field.FieldType);
			statements.Add(Expression.Assign(Expression.Field(row, field), val));
		}
		var bossMember = (MemberInfo?)typeof(MasterClanBattle2MapData.ClanBattle2MapData).GetProperty("BossIds", RuntimeBinding.Members)
			?? typeof(MasterClanBattle2MapData.ClanBattle2MapData).GetField("BossIds", RuntimeBinding.Members)
			?? throw new MissingMemberException(typeof(MasterClanBattle2MapData.ClanBattle2MapData).FullName, "BossIds");
		statements.Add(bossMember is PropertyInfo prop
			? Expression.Assign(Expression.Property(row, prop), bossIds)
			: Expression.Assign(Expression.Field(row, (FieldInfo)bossMember), bossIds));
		return Expression.Lambda<Action<MasterClanBattle2MapData.ClanBattle2MapData, int[], int[]>>(Expression.Block(statements), row, values, bossIds).Compile();
	}
	private static MasterClanBattle2MapData.ClanBattle2MapData PrepareClanMap(int[] values, int[] bossIds)
	{
		// Named deployed input projection; full product row constructor remains an explicit boundary.
		var row = (MasterClanBattle2MapData.ClanBattle2MapData)RuntimeHelpers.GetUninitializedObject(typeof(MasterClanBattle2MapData.ClanBattle2MapData));
		clanMapSetter(row, values, bossIds);
		return row;
	}
	private static void ApplyClanMap(MasterClanBattle2MapData master, ClanBattleMap map)
	{
		// The training ground enumerates the primary index in map ID order before looking up the period group.
		var index = master.dictionary;
		var rows = index.Where(pair => pair.Value.clan_battle_id != map.ClanBattleId).ToDictionary();
		foreach (var row in map.Rows)
		{
			var runtimeRow = PrepareClanMap([map.ClanBattleId, row.LapFrom, row.LapTo, row.AuraEffect, row.Phase], row.Bosses.Select(slot => slot.BossId).ToArray());
			rows.Add(row.Id, runtimeRow);
		}
		index.Clear();
		foreach (var pair in rows.OrderBy(pair => pair.Key)) index.Add(pair.Key, pair.Value);
	}

	internal static string Column(string name) => string.Concat(name.Select(character => char.IsUpper(character) ? "_" + char.ToLowerInvariant(character) : character.ToString())).TrimStart('_');
	internal int[] EnemyPartLookupIds(IEnumerable<int> parentIds)
	{
		ArgumentNullException.ThrowIfNull(parentIds);
		var table = Manager.masterEnemyMParts ?? throw new InvalidOperationException("Enemy part table must be loaded before preparing part lookups.");
		return parentIds.Distinct().Select(table.Get).OfType<MasterEnemyMParts.EnemyMParts>()
			.SelectMany(parts => Enumerable.Range(1, 5).Select(parts.GetChildUnitId)).Where(id => id != 0).Distinct().ToArray();
	}
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public void PrepareEnemyLookupMisses(IEnumerable<int> ids, bool allowLabyrinth = false)
	{
		// Exact Native fallback order, including Sekai's different key. Dedicated Labyrinth rows
		// are projected only when the caller explicitly enables that input scope.
		var resolved = new Dictionary<int, Func<object?>>();
		var requested = ids.Distinct().ToArray();
		foreach (int id in requested)
		{
			if (RuntimeBinding.Call(Manager.masterEnemyParameter, "Get", id) is not null) continue;
			foreach (string name in new[] { "event", "tower", "sekai", "shiori", "sre", "talent_quest", "abyss", "acn", "mirage", "seven", "labyrinth", "mre", "invasion", "hunt", "empress" })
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
		[MethodImpl(MethodImplOptions.AggressiveOptimization)]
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
		[MethodImpl(MethodImplOptions.AggressiveOptimization)]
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

	private sealed class MasterTableBinding
	{
		public readonly Type KeyType;
		public readonly Type RowType;
		public readonly Func<object> CreateMaster;
		public readonly Action<MasterDataManager, object> SetOnManager;
		public readonly Func<object, IDictionary> GetLazyCache;
		public readonly Action<object, IDictionary>? SetStrictCache;
		public MasterTableBinding(Type keyType, Type rowType, Func<object> createMaster, Action<MasterDataManager, object> setOnManager, Func<object, IDictionary> getLazyCache, Action<object, IDictionary>? setStrictCache)
		{
			KeyType = keyType; RowType = rowType; CreateMaster = createMaster; SetOnManager = setOnManager; GetLazyCache = getLazyCache; SetStrictCache = setStrictCache;
		}
	}
	private static readonly ConcurrentDictionary<string, MasterTableBinding> tableBindings = new();
	private static readonly ConcurrentDictionary<(Type, string), Func<object, object?>> fieldGetters = new();
	private static readonly ConcurrentDictionary<Type, (Func<object, int> ContentType, Func<object, int> Target1)> contentTargetGetters = new();
	private static readonly ConcurrentDictionary<ConstructorInfo, Func<SqliteDataReader, int[], object>> scalarReaderFactories = new();
	private static readonly MethodInfo readInt32Method = typeof(RuntimeMasterData).GetMethod(nameof(ReadInt32), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readInt64Method = typeof(RuntimeMasterData).GetMethod(nameof(ReadInt64), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readDoubleMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadDouble), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readSingleMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadSingle), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readByteMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadByte), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readBooleanMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadBoolean), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readStringMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadString), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readIsNullMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadIsNull), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly MethodInfo readConvertMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadConvert), BindingFlags.Static | BindingFlags.NonPublic)!;
	private static readonly (string[] Columns, Action<MasterUnitData.UnitData, SqliteDataReader, int[]> ReadRow) unitDataReader = CompileUnitDataReader();

	private static MasterTableBinding GetTableBinding(string property)
		=> tableBindings.TryGetValue(property, out var cached) ? cached : tableBindings.GetOrAdd(property, CompileTableBinding);

	private static MasterTableBinding CompileTableBinding(string property)
	{
		var prop = typeof(MasterDataManager).GetProperty(property) ?? throw new MissingMemberException(typeof(MasterDataManager).FullName, property);
		var type = prop.PropertyType;
		var ctor = type.GetConstructors().Single();
		var ctorParam = ctor.GetParameters().Single();
		var createMaster = Expression.Lambda<Func<object>>(
			Expression.Convert(Expression.New(ctor, Expression.Constant(null, ctorParam.ParameterType)), typeof(object))).Compile();
		var mgrParam = Expression.Parameter(typeof(MasterDataManager));
		var valParam = Expression.Parameter(typeof(object));
		Action<MasterDataManager, object> setOnManager;
		if (prop.SetMethod is not null)
		{
			setOnManager = Expression.Lambda<Action<MasterDataManager, object>>(
				Expression.Call(mgrParam, prop.SetMethod, Expression.Convert(valParam, type)), mgrParam, valParam).Compile();
		}
		else
		{
			setOnManager = (m, v) => RuntimeBinding.Set(m, property, v);
		}
		var cacheField = type.GetField("_lazyPrimaryKeyDictionary", RuntimeBinding.Members) ?? throw new MissingFieldException(type.FullName, "_lazyPrimaryKeyDictionary");
		var types = cacheField.FieldType.GetGenericArguments();
		var objParam = Expression.Parameter(typeof(object));
		var getLazyCache = Expression.Lambda<Func<object, IDictionary>>(
			Expression.Convert(Expression.Field(Expression.Convert(objParam, type), cacheField), typeof(IDictionary)), objParam).Compile();
		var strictField = type.GetField("_strictPrimaryKeyDictionary", RuntimeBinding.Members);
		Action<object, IDictionary>? setStrictCache = null;
		if (strictField is not null)
		{
			var dictParam = Expression.Parameter(typeof(IDictionary));
			setStrictCache = Expression.Lambda<Action<object, IDictionary>>(
				Expression.Assign(Expression.Field(Expression.Convert(objParam, type), strictField), Expression.Convert(dictParam, strictField.FieldType)), objParam, dictParam).Compile();
		}
		return new MasterTableBinding(types[0], types[1], createMaster, setOnManager, getLazyCache, setStrictCache);
	}

	private static object? GetFieldValue(object target, string fieldName)
	{
		var type = target.GetType();
		var getter = fieldGetters.TryGetValue((type, fieldName), out var cached) ? cached : fieldGetters.GetOrAdd((type, fieldName), static key =>
		{
			FieldInfo? field = null;
			for (Type? t = key.Item1; t is not null && field is null; t = t.BaseType)
				field = t.GetField(key.Item2, RuntimeBinding.Members | BindingFlags.DeclaredOnly);
			if (field is null) throw new MissingFieldException(key.Item1.FullName, key.Item2);
			var p = Expression.Parameter(typeof(object));
			return Expression.Lambda<Func<object, object?>>(Expression.Convert(Expression.Field(Expression.Convert(p, field.DeclaringType!), field), typeof(object)), p).Compile();
		});
		return getter(target);
	}

	private static (Func<object, int> ContentType, Func<object, int> Target1) GetContentTargetGetters(Type rowType)
		=> contentTargetGetters.TryGetValue(rowType, out var cached) ? cached : contentTargetGetters.GetOrAdd(rowType, static type =>
		{
			static Func<object, int> CompileIntGetter(Type t, string fieldName)
			{
				var f = t.GetField(fieldName, RuntimeBinding.Members) ?? throw new MissingFieldException(t.FullName, fieldName);
				var p = Expression.Parameter(typeof(object));
				Expression access = Expression.Field(Expression.Convert(p, f.DeclaringType!), f);
				if (access.Type != typeof(int)) access = Expression.Convert(access, typeof(int));
				return Expression.Lambda<Func<object, int>>(access, p).Compile();
			}
			return (CompileIntGetter(type, "_content_type"), CompileIntGetter(type, "_target_value_1"));
		});

	private static bool IsPureScalarRowType(Type rowType)
		=> rowType == typeof(MasterEnemyParameter.EnemyParameter)
		|| rowType == typeof(MasterSkillAction.SkillAction)
		|| rowType == typeof(MasterUnitEnemyData.UnitEnemyData)
		|| rowType == typeof(MasterEnemyTalentWeakness.EnemyTalentWeakness)
		|| rowType == typeof(MasterUnitTalent.UnitTalent)
		|| rowType == typeof(MasterUnitRoleData.UnitRoleData)
		|| rowType == typeof(MasterExEquipmentData.ExEquipmentData)
		|| rowType == typeof(MasterEnemyIgnoreSkillRf.EnemyIgnoreSkillRf)
		|| rowType == typeof(MasterEnemyEnableVoice.EnemyEnableVoice)
		|| rowType == typeof(MasterLabyrinthRelicEffect.LabyrinthRelicEffect)
		|| rowType == typeof(MasterRelicSkillExecTime.RelicSkillExecTime)
		|| rowType == typeof(MasterRelicActionExecTime.RelicActionExecTime)
		|| rowType == typeof(MasterUnitSkillDataRf.UnitSkillDataRf)
		|| rowType == typeof(MasterSpskillLvInitializeData.SpskillLvInitializeData)
		|| rowType == typeof(MasterSpBattleVoice.SpBattleVoice)
		|| rowType == typeof(MasterContentReleaseData.ContentReleaseData)
		|| rowType == typeof(MasterDodgeTpRecovery.DodgeTpRecovery)
		|| rowType == typeof(MasterAilmentData.AilmentData)
		|| rowType == typeof(MasterLabyrinthSetting.LabyrinthSetting)
		|| rowType == typeof(MasterTalent.Talent)
		|| rowType == typeof(MasterTpRecoveryAt.TpRecoveryAt)
		|| rowType == typeof(MasterHpDrainAt.HpDrainAt)
		|| rowType == typeof(MasterPositionSetting.PositionSetting)
		|| rowType == typeof(MasterUnitConversion.UnitConversion)
		|| rowType == typeof(MasterExceptEr.ExceptEr);

	private static int ReadInt32(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
	private static long ReadInt64(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0L : reader.GetInt64(ordinal);
	private static double ReadDouble(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0d : reader.GetDouble(ordinal);
	private static float ReadSingle(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0f : (float)reader.GetDouble(ordinal);
	private static byte ReadByte(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? (byte)0 : (byte)reader.GetInt32(ordinal);
	private static bool ReadBoolean(SqliteDataReader reader, int ordinal) => !reader.IsDBNull(ordinal) && reader.GetInt64(ordinal) != 0;
	private static string ReadString(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? "" : reader.GetString(ordinal);
	private static bool ReadIsNull(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal);
	private static object ReadConvert(SqliteDataReader reader, int ordinal, Type targetType)
		=> Convert.ChangeType(reader.IsDBNull(ordinal) ? targetType == typeof(string) ? "" : 0 : reader.GetValue(ordinal), targetType, CultureInfo.InvariantCulture);

	private static Func<SqliteDataReader, int[], object> CompileScalarReader(ConstructorInfo constructor)
	{
		var readerParam = Expression.Parameter(typeof(SqliteDataReader));
		var ordinalsParam = Expression.Parameter(typeof(int[]));
		var parameters = constructor.GetParameters();
		var args = new Expression[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			var p = parameters[i];
			var ordExpr = Expression.ArrayIndex(ordinalsParam, Expression.Constant(i));
			if (p.Name == "nameIsNull")
				args[i] = Expression.Call(readIsNullMethod, readerParam, ordExpr);
			else if (p.ParameterType == typeof(int))
				args[i] = Expression.Call(readInt32Method, readerParam, ordExpr);
			else if (p.ParameterType == typeof(long))
				args[i] = Expression.Call(readInt64Method, readerParam, ordExpr);
			else if (p.ParameterType == typeof(double))
				args[i] = Expression.Call(readDoubleMethod, readerParam, ordExpr);
			else if (p.ParameterType == typeof(float))
				args[i] = Expression.Call(readSingleMethod, readerParam, ordExpr);
			else if (p.ParameterType == typeof(byte))
				args[i] = Expression.Call(readByteMethod, readerParam, ordExpr);
			else if (p.ParameterType == typeof(bool))
				args[i] = Expression.Call(readBooleanMethod, readerParam, ordExpr);
			else if (p.ParameterType == typeof(string))
				args[i] = Expression.Call(readStringMethod, readerParam, ordExpr);
			else
				args[i] = Expression.Convert(Expression.Call(readConvertMethod, readerParam, ordExpr, Expression.Constant(p.ParameterType)), p.ParameterType);
		}
		var body = Expression.Convert(Expression.New(constructor, args), typeof(object));
		return Expression.Lambda<Func<SqliteDataReader, int[], object>>(body, readerParam, ordinalsParam).Compile();
	}

	private static int[] ResolveConstructorOrdinals(string table, ConstructorInfo rowConstructor, SqliteDataReader reader)
	{
		var columns = new Dictionary<string, int>(reader.FieldCount, StringComparer.Ordinal);
		for (int i = 0; i < reader.FieldCount; i++) columns.Add(reader.GetName(i), i);
		var parameters = rowConstructor.GetParameters();
		var ordinals = new int[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			string name = ConstructorColumn(table, parameters[i].Name!, columns);
			if (!columns.TryGetValue(name, out int ord)) throw new InvalidDataException(table + " missing required constructor column " + name);
			ordinals[i] = ord;
		}
		return ordinals;
	}

	internal object Load(string property, string table, string? order = null)
		=> LoadCore(property, table, order, null);
	private object LoadScoped(string property, string table, IReadOnlyCollection<int>? selectedKeys)
		=> LoadCore(property, table, null, selectedKeys);
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private object LoadCore(string property, string table, string? order, IReadOnlyCollection<int>? selectedKeys)
	{
		var binding = GetTableBinding(property);
		var master = binding.CreateMaster();
		binding.SetOnManager(Manager, master);
		var cache = binding.GetLazyCache(master);
		bool loaded = false;
		var rows = tableRows.GetOrAdd(identity, (property, table, order), _ =>
		{
			var inputs = ReadTableRows(table, order, binding.KeyType, binding.RowType, selectedKeys is null ? cache : null);
			loaded = selectedKeys is null;
			return inputs;
		});
		if (!loaded)
		{
			if (selectedKeys is not null) rows.PopulateSelected(cache, selectedKeys);
			else rows.Populate(cache);
		}
		binding.SetStrictCache?.Invoke(master, cache);
		return master;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private ITableRows ReadTableRows(string table, string? order, Type keyType, Type rowType, IDictionary? firstTable)
	{
		var constructor = rowType.GetConstructors().Where(item => item.GetParameters().All(parameter => parameter.ParameterType.IsPrimitive || parameter.ParameterType == typeof(string)))
			.OrderByDescending(item => item.GetParameters().Length).FirstOrDefault()
			?? throw new InvalidDataException("No row input constructor: " + rowType.FullName);
		using var command = Select(table, order);
		using var reader = command.ExecuteReader();
		var ordinals = ResolveConstructorOrdinals(table, constructor, reader);
		var rows = new List<(object Key, object Source)>();
		if (table == "clan_battle_2_map_data")
		{
			var columns = ClanMapColumns.Select(reader.GetOrdinal).ToArray();
			var bosses = Enumerable.Range(1, 5).Select(index => reader.GetOrdinal("boss_id_" + index)).ToArray();
			int keyOrdinal = ordinals[0];
			static object CreateClanRow(object source)
			{
				var (values, bossIds) = ((int[], int[]))source;
				return PrepareClanMap(values, (int[])bossIds.Clone());
			}
			while (reader.Read())
			{
				object key = ReadInt32(reader, keyOrdinal);
				var vals = new int[columns.Length];
				for (int i = 0; i < columns.Length; i++) vals[i] = reader.GetInt32(columns[i]);
				var bossIds = new int[bosses.Length];
				for (int i = 0; i < bosses.Length; i++) bossIds[i] = reader.GetInt32(bosses[i]);
				var source = (vals, bossIds);
				if (firstTable is not null) firstTable.Add(key, CreateClanRow(source));
				rows.Add((key, source));
			}
			return CreateTableRows(keyType, rowType, rows, CreateClanRow, indexByKey: false);
		}

		// Verified pure-scalar tables consist solely of scalar assignments with no mutable reference fields or SetUp side effects.
		// Replay the other constructors, including SkillData.SetUp, in table order under the active manager.
		bool scalar = IsPureScalarRowType(rowType);
		bool indexByKey = keyType == typeof(int) && table is "skill_action" or "skill_data" or "unit_skill_data" or "unit_attack_pattern" or "unit_enemy_data" or "enemy_parameter" or "enemy_m_parts" or "enemy_talent_weakness" or "talent_formation_overwrite" or "extra_effect_data";
		if (scalar)
		{
			var readRow = scalarReaderFactories.GetOrAdd(constructor, CompileScalarReader);
			var parameters = constructor.GetParameters();
			var keyParamType = parameters[0].ParameterType;
			int ord0 = ordinals[0];
			int ord1 = ordinals.Length > 1 ? ordinals[1] : -1;
			while (reader.Read())
			{
				object key = keyType == typeof(int) && keyParamType == typeof(int)
					? SharedBoxes.Share(ReadInt32(reader, ord0))!
					: keyType == typeof(ulong)
						? unchecked((uint)ReadInt32(reader, ord0) | ((ulong)(uint)ReadInt32(reader, ord1) << 32))
						: ReadConvert(reader, ord0, keyType);
				var row = readRow(reader, ordinals);
				if (firstTable is not null) firstTable.Add(key, row);
				rows.Add((key, RuntimeBinding.ShallowClone(row)));
			}
			return CreateTableRows(keyType, rowType, rows, RuntimeBinding.ShallowClone, indexByKey);
		}
		var create = factories.GetOrAdd(constructor, CompileFactory);
		var arguments = ReadArguments(table, constructor, reader, ordinals);
		while (reader.Read())
		{
			var values = arguments();
			object key = values[0]!;
			if (keyType == typeof(ulong))
				key = unchecked(Convert.ToUInt32(values[0], CultureInfo.InvariantCulture) | ((ulong)Convert.ToUInt32(values[1], CultureInfo.InvariantCulture) << 32));
			if (firstTable is not null) firstTable.Add(key, create(values));
			for (int i = 0; i < values.Length; i++) values[i] = SharedBoxes.Share(values[i]);
			rows.Add((key, values));
		}
		return CreateTableRows(keyType, rowType, rows, source => create((object?[])source), indexByKey);
	}

	private static readonly ConcurrentDictionary<ConstructorInfo, Func<object?[], object>> factories = new();

	private SqliteCommand Select(string table, string? order)
	{
		var command = database.CreateCommand();
		command.CommandText = "SELECT * FROM \"" + table + "\"" + (order is null ? "" : " ORDER BY \"" + order + "\"");
		return command;
	}

	/// <summary>Maps constructor parameters to columns once; the returned reader converts the current row.</summary>
	private static Func<object?[]> ReadArguments(string table, ConstructorInfo rowConstructor, SqliteDataReader reader)
		=> ReadArguments(table, rowConstructor, reader, ResolveConstructorOrdinals(table, rowConstructor, reader));
	private static Func<object?[]> ReadArguments(string table, ConstructorInfo rowConstructor, SqliteDataReader reader, int[] ordinals)
	{
		var parameters = rowConstructor.GetParameters();
		var kinds = new byte[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			var p = parameters[i];
			kinds[i] = p.Name == "nameIsNull" ? (byte)1
				: p.ParameterType == typeof(int) ? (byte)2
				: p.ParameterType == typeof(long) ? (byte)3
				: p.ParameterType == typeof(double) ? (byte)4
				: p.ParameterType == typeof(float) ? (byte)5
				: p.ParameterType == typeof(byte) ? (byte)6
				: p.ParameterType == typeof(bool) ? (byte)7
				: p.ParameterType == typeof(string) ? (byte)8
				: (byte)0;
		}
		return () =>
		{
			var arguments = new object?[parameters.Length];
			for (int index = 0; index < parameters.Length; index++)
			{
				int ordinal = ordinals[index];
				arguments[index] = kinds[index] switch
				{
					1 => ReadIsNull(reader, ordinal),
					2 => ReadInt32(reader, ordinal),
					3 => ReadInt64(reader, ordinal),
					4 => ReadDouble(reader, ordinal),
					5 => ReadSingle(reader, ordinal),
					6 => ReadByte(reader, ordinal),
					7 => ReadBoolean(reader, ordinal),
					8 => ReadString(reader, ordinal),
					_ => ReadConvert(reader, ordinal, parameters[index].ParameterType)
				};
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

	private static (string[] Columns, Action<MasterUnitData.UnitData, SqliteDataReader, int[]> ReadRow) CompileUnitDataReader()
	{
		var fields = typeof(MasterUnitData.UnitData).GetFields(RuntimeBinding.Members)
			.Where(field => !field.IsStatic && field.Name != "<VisualChangeFlag>k__BackingField").ToArray();
		var columns = new string[fields.Length];
		var rowParam = Expression.Parameter(typeof(MasterUnitData.UnitData));
		var readerParam = Expression.Parameter(typeof(SqliteDataReader));
		var ordinalsParam = Expression.Parameter(typeof(int[]));
		var wrapMethod = typeof(RuntimeMasterData).GetMethod(nameof(ReadWrapped), BindingFlags.Static | BindingFlags.NonPublic)!;
		var statements = new Expression[fields.Length];
		for (int i = 0; i < fields.Length; i++)
		{
			var field = fields[i];
			columns[i] = field.Name switch
			{
				"_AtkCastTime" => "normal_atk_cast_time",
				"_CutIn1" => "cutin_1",
				"_CutIn2" => "cutin_2",
				"<VisualChangeFlag>k__BackingField" => "visual_change_flag",
				_ => Column(field.Name)
			};
			var ordExpr = Expression.ArrayIndex(ordinalsParam, Expression.Constant(i));
			Expression valueExpr;
			var ft = field.FieldType;
			if (ft == typeof(int)) valueExpr = Expression.Call(readInt32Method, readerParam, ordExpr);
			else if (ft == typeof(long)) valueExpr = Expression.Call(readInt64Method, readerParam, ordExpr);
			else if (ft == typeof(double)) valueExpr = Expression.Call(readDoubleMethod, readerParam, ordExpr);
			else if (ft == typeof(float)) valueExpr = Expression.Call(readSingleMethod, readerParam, ordExpr);
			else if (ft == typeof(byte)) valueExpr = Expression.Call(readByteMethod, readerParam, ordExpr);
			else if (ft == typeof(bool)) valueExpr = Expression.Call(readBooleanMethod, readerParam, ordExpr);
			else if (ft == typeof(string)) valueExpr = Expression.Call(readStringMethod, readerParam, ordExpr);
			else if (ft.IsEnum) valueExpr = Expression.Convert(Expression.Call(readInt32Method, readerParam, ordExpr), ft);
			else
			{
				var conversion = ft.GetMethods(BindingFlags.Public | BindingFlags.Static).SingleOrDefault(m => m.Name == "op_Implicit" && m.ReturnType == ft);
				if (conversion is not null)
				{
					var srcType = conversion.GetParameters()[0].ParameterType;
					Expression rawExpr = srcType == typeof(int) ? Expression.Call(readInt32Method, readerParam, ordExpr)
						: srcType == typeof(long) ? Expression.Call(readInt64Method, readerParam, ordExpr)
						: srcType == typeof(double) ? Expression.Call(readDoubleMethod, readerParam, ordExpr)
						: srcType == typeof(float) ? Expression.Call(readSingleMethod, readerParam, ordExpr)
						: srcType == typeof(string) ? Expression.Call(readStringMethod, readerParam, ordExpr)
						: Expression.Convert(Expression.Call(readConvertMethod, readerParam, ordExpr, Expression.Constant(srcType)), srcType);
					valueExpr = Expression.Call(conversion, rawExpr);
				}
				else
				{
					valueExpr = Expression.Convert(Expression.Call(wrapMethod, readerParam, ordExpr, Expression.Constant(ft)), ft);
				}
			}
			statements[i] = Expression.Assign(Expression.Field(rowParam, field), valueExpr);
		}
		var compiled = Expression.Lambda<Action<MasterUnitData.UnitData, SqliteDataReader, int[]>>(Expression.Block(statements), rowParam, readerParam, ordinalsParam).Compile();
		return (columns, compiled);
	}
	private static object ReadWrapped(SqliteDataReader reader, int ordinal, Type type) => Wrap(reader.GetValue(ordinal), type);

	private void LoadUnitMetadata()
	{
		var binding = GetTableBinding("masterUnitData");
		var master = (MasterUnitData)binding.CreateMaster();
		binding.SetOnManager(Manager, master);
		var rows = (Dictionary<int, MasterUnitData.UnitData>)binding.GetLazyCache(master);
		tableRows.GetOrAdd(identity, ("masterUnitData", "unit_data", null), _ => ReadUnitMetadata()).Populate(rows);
		// Native MasterUnitEnemyData.WholeWarmUp projects this session's enemy rows into the same cache.
		var enemyDict = (Dictionary<int, MasterUnitEnemyData.UnitEnemyData>)GetTableBinding("masterUnitEnemyData").GetLazyCache(Manager.masterUnitEnemyData);
		foreach (var enemy in enemyDict.Values)
		{
			var row = new MasterUnitData.UnitData(enemy);
			rows.Add((int)row.UnitId, row);
		}
		binding.SetStrictCache?.Invoke(master, rows);
	}

	private ITableRows ReadUnitMetadata()
	{
		var rows = new List<(int Key, object Source)>();
		using var command = database.CreateCommand(); command.CommandText = "SELECT * FROM unit_data";
		using var reader = command.ExecuteReader();
		var (columns, readRow) = unitDataReader;
		var ordinals = new int[columns.Length];
		for (int i = 0; i < columns.Length; i++) ordinals[i] = reader.GetOrdinal(columns[i]);
		int unitIdOrdinal = reader.GetOrdinal("unit_id");
		while (reader.Read())
		{
			var row = (MasterUnitData.UnitData)RuntimeHelpers.GetUninitializedObject(typeof(MasterUnitData.UnitData));
			readRow(row, reader, ordinals);
			rows.Add((reader.GetInt32(unitIdOrdinal), row));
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
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private void GroupContentTarget<TRow>(object master, string field, BattleMasterScope? scope) where TRow : class
	{
		var groups = (Dictionary<ulong, List<TRow>>)GetFieldValue(master, field)!;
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
		var (getContentType, getTarget1) = GetContentTargetGetters(typeof(TRow));
		var cache = (Dictionary<int, TRow>)GetFieldValue(master, "_lazyPrimaryKeyDictionary")!;
		foreach (var row in cache.Values)
		{
			int category = getContentType(row);
			int target = getTarget1(row);
			ulong key = unchecked((uint)category | ((ulong)(uint)target << 32));
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
		if (scope is not null)
		{
			groups.EnsureCapacity(scope.ContentTargetKeys.Count);
			foreach (ulong key in scope.ContentTargetKeys)
				groups.TryAdd(key, new List<TRow>());
		}
	}
	// Unique secondary-key cache (the Native _SelectWith* single-row query); absent keys stay misses.
	private static void Index(object master, string field, string column)
	{
		var index = (IDictionary)GetFieldValue(master, field)!;
		foreach (object row in ((IDictionary)GetFieldValue(master, "_lazyPrimaryKeyDictionary")!).Values)
			index.Add((int)(global::System.Int32)GetFieldValue(row, column)!, row);
	}
	private void Group<TRow>(object master, string field, Func<TRow, int> groupKey, string keySql)
	{
		var groups = (Dictionary<int, List<TRow>>)GetFieldValue(master, field)!;
		var keys = Keys(keySql);
		groups.EnsureCapacity(keys.Length + 1);
		foreach (int key in keys) groups.Add(key, new List<TRow>());
		groups.TryAdd(0, new List<TRow>());
		foreach (TRow row in ((IDictionary)GetFieldValue(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int key = groupKey(row);
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
	}
	private static void GroupScoped<TRow>(object master, string field, Func<TRow, int> groupKey, IReadOnlyCollection<int> scopedKeys)
	{
		var groups = (Dictionary<int, List<TRow>>)GetFieldValue(master, field)!;
		foreach (TRow row in ((IDictionary)GetFieldValue(master, "_lazyPrimaryKeyDictionary")!).Values)
		{
			int key = groupKey(row);
			if (!groups.TryGetValue(key, out var list)) groups.Add(key, list = new());
			list.Add(row);
		}
		groups.TryAdd(0, new List<TRow>());
		foreach (int key in scopedKeys) groups.TryAdd(key, new List<TRow>());
	}

	private sealed record BattleMasterScope(int Category, HashSet<int> UnitIds, HashSet<int> UnitSkillIds, HashSet<int> SkillIds, int[] SortedSkillIds, HashSet<int> ActionIds, HashSet<int> AttackPatternIds, HashSet<ulong> ContentTargetKeys, List<int> FormationOverwriteIds, List<int> ExtraEffectIds);
	private sealed record MasterClosureGraph(
		Dictionary<int, int> EnemyUnitId,
		Dictionary<int, int[]> EnemyParts,
		Dictionary<int, int> ConversionByOriginal,
		Dictionary<int, int> OriginalByConversion,
		Dictionary<(int ContentType, int Target1), int[]> ExtraEffectEnemies,
		Dictionary<ulong, int[]> ExtraEffectDataIds,
		Dictionary<ulong, int[]> TalentFormationOverwriteIds,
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
		var extraDataIds = new Dictionary<ulong, List<int>>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT extra_effect_id, content_type, target_value_1, enemy_id_1, enemy_id_2, enemy_id_3, enemy_id_4, enemy_id_5 FROM extra_effect_data";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int rowId = reader.GetInt32(0), ct = reader.GetInt32(1), t1 = reader.GetInt32(2);
				ulong ukey = unchecked((uint)ct | ((ulong)(uint)t1 << 32));
				if (!extraDataIds.TryGetValue(ukey, out var idList)) extraDataIds.Add(ukey, idList = new List<int>());
				idList.Add(rowId);
				var key = (ct, t1);
				for (int i = 3; i <= 7; i++)
				{
					int eid = reader.GetInt32(i);
					if (eid == 0) continue;
					if (!extraEnemies.TryGetValue(key, out var list)) extraEnemies.Add(key, list = new List<int>());
					list.Add(eid);
				}
			}
		}
		var formationIds = new Dictionary<ulong, List<int>>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = "SELECT id, content_type, target_value_1 FROM talent_formation_overwrite";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				int rowId = reader.GetInt32(0), ct = reader.GetInt32(1), t1 = reader.GetInt32(2);
				ulong ukey = unchecked((uint)ct | ((ulong)(uint)t1 << 32));
				if (!formationIds.TryGetValue(ukey, out var idList)) formationIds.Add(ukey, idList = new List<int>());
				idList.Add(rowId);
			}
		}
		var unitSkills = new Dictionary<int, int[]>();
		using (var cmd = database.CreateCommand())
		{
			cmd.CommandText = """
				SELECT unit_id, union_burst, union_burst_evolution,
				       main_skill_1, main_skill_2, main_skill_3, main_skill_4, main_skill_5, main_skill_6, main_skill_7, main_skill_8, main_skill_9, main_skill_10,
				       main_skill_evolution_1, main_skill_revolution_1, main_skill_evolution_2, main_skill_revolution_2,
				       ex_skill_1, ex_skill_evolution_1, ex_skill_2, ex_skill_evolution_2, ex_skill_3, ex_skill_evolution_3, ex_skill_4, ex_skill_evolution_4, ex_skill_5, ex_skill_evolution_5,
				       sp_union_burst, sp_skill_1, sp_skill_2, sp_skill_3, sp_skill_4, sp_skill_5,
				       sp_skill_evolution_1, sp_skill_revolution_1, sp_skill_evolution_2, sp_skill_revolution_2
				FROM unit_skill_data
				""";
			using var reader = cmd.ExecuteReader();
			var scratch = new List<int>(reader.FieldCount - 1);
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
			var slots = Enumerable.Range(1, SkillInputValidation.SlotCount);
			var columns = slots.Select(i => "action_" + i).Concat(slots.Select(i => "depend_action_" + i));
			cmd.CommandText = "SELECT skill_id, " + string.Join(", ", columns) + " FROM skill_data";
			using var reader = cmd.ExecuteReader();
			var scratch = new List<int>(reader.FieldCount - 1);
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
			extraDataIds.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
			formationIds.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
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

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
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
		uint cat = unchecked((uint)category);
		bool extraCategory = category is not (9 or 32);
		var contentTargetKeys = new HashSet<ulong>(unitIds.Count * (extraCategory ? 3 : 2) + 4);
		foreach (int id in unitIds)
		{
			ulong target = (ulong)(uint)id << 32;
			contentTargetKeys.Add(target | 9u);
			contentTargetKeys.Add(target | 32u);
			if (extraCategory) contentTargetKeys.Add(target | cat);
		}
		contentTargetKeys.Add(cat);
		if (labyrinth is not null && labyrinth.QuestId > 0)
		{
			ulong qTarget = (ulong)(uint)labyrinth.QuestId << 32;
			contentTargetKeys.Add(qTarget | cat);
			contentTargetKeys.Add(qTarget | 59u);
			contentTargetKeys.Add(qTarget | 60u);
		}
		static List<int> CollectContentTargetRowIds(HashSet<ulong> keys, Dictionary<ulong, int[]> index)
		{
			var result = new List<int>();
			HashSet<int>? seen = null;
			foreach (ulong k in keys)
			{
				if (!index.TryGetValue(k, out var ids)) continue;
				seen ??= new HashSet<int>();
				for (int i = 0; i < ids.Length; i++)
					if (seen.Add(ids[i])) result.Add(ids[i]);
			}
			return result;
		}
		var formationOverwriteIds = CollectContentTargetRowIds(contentTargetKeys, graph.TalentFormationOverwriteIds);
		var extraEffectIds = CollectContentTargetRowIds(contentTargetKeys, graph.ExtraEffectDataIds);
		return new(category, unitIds, unitSkillIds, skillIds, sortedSkillIds, actionIds, patternIds, contentTargetKeys, formationOverwriteIds, extraEffectIds);
	}
	public void Dispose()
	{
		if (Manager.masterEnemyParameter is { } enemyTable) PreparedEnemyLookupInputs.Release(enemyTable);
		if (ReferenceEquals(ManagerSingleton<MasterDataManager>.Instance, Manager)) Manager.DestroyInstance();
	}
}
