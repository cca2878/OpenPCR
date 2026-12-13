using global::Elements;
using global::OpenPCR;
using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Impl;
#nullable disable
using System;
using Elements.Battle;
using Elements.Data;

namespace OpenPCR.Host;

public sealed partial class BattleSession
{
	// Preparation and a running battle both access the process-wide Unity random state.
	internal static IDisposable BeginPreparation()
	{
		if (System.Threading.Interlocked.CompareExchange(ref active, 1, 0) != 0) throw new InvalidOperationException("Preparation requires an unowned runtime session.");
		return new PreparationScope();
	}

	private sealed class PreparationScope : IDisposable
	{
		private readonly ScriptingRandom.State previous = ScriptingRandom.Peek();
		public void Dispose()
		{
			try { ScriptingRandom.Current = previous; }
			finally { System.Threading.Interlocked.Exchange(ref active, 0); }
		}
	}

	/// <summary>Create a session using the opening and operations supplied by preparation.</summary>
	public static BattleSession Create(PreparedBattle battle, BattleRunOptions options, Action<BattleProgress> progress = null,
		Action<System.Collections.ICollection> battleLogRows = null, BattleUpdateClock clock = null)
	{
		ArgumentNullException.ThrowIfNull(battle);
		ArgumentNullException.ThrowIfNull(battle.Execution);
		return Create(battle.Inputs, options, battle.Execution, progress, battleLogRows, clock);
	}

	/// <summary>Create a session from complete prepared products.</summary>
	public static BattleSession Create(PreparedBattleInputs input, BattleRunOptions options, BattleExecutionInputs execution = null,
		Action<BattleProgress> progress = null, Action<System.Collections.ICollection> battleLogRows = null, BattleUpdateClock clock = null)
	{
		ArgumentNullException.ThrowIfNull(input);
		ArgumentNullException.ThrowIfNull(options);
		var definition = input.Definition;
		var arena = input.Products.Arena;
		input.Products.Validate(definition);
		execution ??= arena is null ? BattleExecutionInputs.Manual() : new BattleExecutionInputs(true, Array.Empty<int>(), Array.Empty<PlayerOperation>());
		if (options.MaxEngineFrames <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxEngineFrames));
		execution = execution.Copy();
		if (input.Labyrinth is not null && execution.Operations.Length != 0)
			throw new NotSupportedException("Labyrinth does not support in-battle player operations.");
		if (arena is not null && (!execution.Auto || execution.ReserveUnitIds.Length != 0 || execution.Operations.Length != 0))
			throw new System.IO.InvalidDataException("Arena requires AUTO and empty SET and operation lists.");
		if (PreparedAnimKitLoads.IsInitialized || SceneScripting.IsInitialized || ScriptingTime.IsInitialized || PreparedSceneOperations.IsInitialized || PreparedTransformInputs.IsInitialized || PreparedCoroutineOperations.IsInitialized || ManagerSingleton<ApiManager>.Instance != null || ManagerSingleton<DialogManager>.Instance != null || ManagerSingleton<MovieManager>.Instance != null || ManagerSingleton<ViewManager>.Instance != null || ManagerSingleton<SaveDataManager>.Instance != null || Singleton<TempData>.Instance != null || Singleton<ClanBattleTempData>.Instance != null || Singleton<BattleResourceManager>.Instance != null || Singleton<BattleUnitLoader>.Instance != null || SingletonMonoBehaviour<ExceptUIRoot>.Instance != null || SingletonMonoBehaviour<BattleHeaderController>.Instance != null || ManagerSingleton<MasterDataManager>.Instance != null || Singleton<UserData>.Instance != null || ManagerSingleton<ResourceManager>.Instance != null || RuntimeBinding.Get(typeof(BaseSingletonTree), "rootNode") != null) throw new InvalidOperationException("Battle requires an unowned runtime session.");
		if (global::OpenPCR.Foundation.Toolbox.ResourcesManager is not null) throw new InvalidOperationException("Resource bundle mode is already owned.");
		if (System.Threading.Interlocked.CompareExchange(ref active, 1, 0) != 0) throw new InvalidOperationException("Only one battle session may run in a process.");
		var session = new BattleSession(options, progress);
		try
		{
			session.previousRandom = ScriptingRandom.Current;
			var database = session.Own(new ResourceDatabases(options.Resources, definition.MasterVersion));
			if (arena is not null) database.RequireArenaResources(arena, input.Products.Account);
			var master = session.Own(new RuntimeMasterData(database));
			master.LoadBattleTables(input);
			if (input.Labyrinth is not null)
			{
				master.LoadLabyrinthRelicTables();
				master.PrepareLabyrinthQuestLookups(definition.Scene.Category, input.Labyrinth.QuestId);
			}
			var party = input.Consume(master);
			session.arenaWaveNumber = arena?.WaveNumber ?? 0;
			session.battleIndex = arena is null ? input.Labyrinth?.Ex?.PartyIndex ?? 0 : arena.WaveNumber - 1;
			session.Initialize(definition, input.Products.Parameters, input.Products.Account, input.Products.Team, party, database, master,
				execution, battleLogRows, input.Labyrinth, arena, clock ?? BattleUpdateClock.FixedRate(60));
			return session;
		}
		catch { session.Dispose(); throw; }
	}
}
