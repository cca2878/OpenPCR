using System.Collections.Generic;

namespace Elements.Data
{
	public class MasterClanBattleSMapData : AbstractMasterData
	{
		public class ClanBattleSMapData : InterfaceClanBattleMapData
		{
			protected global::System.Int32 _clan_battle_id;
			[global::OpenPCR.ImplicitMigration("4a4f9ad1-8451-4e2a-a158-cdf36afc5664")]
			public global::System.Int32 clan_battle_id => _clan_battle_id;
			protected global::System.Int32 _lap_num_from;
			[global::OpenPCR.ImplicitMigration("52466d11-df79-4eb4-9cac-5bc37b5d3138")]
			public global::System.Int32 lap_num_from => _lap_num_from;
			protected global::System.Int32 _lap_num_to;
			[global::OpenPCR.ImplicitMigration("fd9b0706-b942-4a60-841c-2187414e7bdc")]
			public global::System.Int32 lap_num_to => _lap_num_to;
			protected global::System.Int32 _aura_effect;
			[global::OpenPCR.ImplicitMigration("84e0975a-3e1f-44a3-9672-35249adfb675")]
			public global::System.Int32 aura_effect => _aura_effect;
			protected global::System.Int32 _phase;
			[global::OpenPCR.ImplicitMigration("c13140ce-eca6-4618-b75a-2920ba7c92a8")]
			public global::System.Int32 phase => _phase;
			[global::OpenPCR.ImplicitMigration("ecf31351-b6ff-4f74-bf93-b111cea33bdc")]
			public int LapNumFrom => lap_num_from;
			[global::OpenPCR.ImplicitMigration("2a120e37-c5a8-4472-b326-4011ebd46dd2")]
			public int LapNumTo => lap_num_to;
			[global::OpenPCR.ImplicitMigration("e2d6de4d-3bf7-4d70-b02c-b9ff945591fc")]
			public int AuraEffect => aura_effect;
			[global::OpenPCR.ImplicitMigration("2bfe2be2-5589-4ee6-aab2-ac8175897a13")]
			public int Phase => phase;
			public int[] BossIds { get; private set; }

			[global::OpenPCR.Migration("181f5e9c-1167-4db1-a67d-408ebdc1d155")]
			public ClanBattleSMapData(int id = 0, int clan_battle_id = 0, int map_bg = 0, int difficulty = 0, int lap_num_from = 0, int lap_num_to = 0, int boss_id_1 = 0, int boss_id_2 = 0, int boss_id_3 = 0, int boss_id_4 = 0, int boss_id_5 = 0, int extra_battle_flag1 = 0, int extra_battle_flag2 = 0, int extra_battle_flag3 = 0, int extra_battle_flag4 = 0, int extra_battle_flag5 = 0, int aura_effect = 0, int phase = 0, int wave_group_id_1 = 0, int wave_group_id_2 = 0, int wave_group_id_3 = 0, int wave_group_id_4 = 0, int wave_group_id_5 = 0, int fix_reward_id_1 = 0, int fix_reward_id_2 = 0, int fix_reward_id_3 = 0, int fix_reward_id_4 = 0, int fix_reward_id_5 = 0, int damage_rank_id_1 = 0, int damage_rank_id_2 = 0, int damage_rank_id_3 = 0, int damage_rank_id_4 = 0, int damage_rank_id_5 = 0, double reward_gold_coefficient = 0.0, int limited_mana = 0, int last_attack_reward_id = 0, double score_coefficient_1 = 0.0, double score_coefficient_2 = 0.0, double score_coefficient_3 = 0.0, double score_coefficient_4 = 0.0, double score_coefficient_5 = 0.0, int param_adjust_id = 0, int param_adjust_interval = 0)
			{
				// Complete master-row materialization is a resource production boundary; combat lap/phase/aura readers consume the prepared integer fields.
				throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleSMapData+ClanBattleSMapData::.ctor");
			}
		}

		private MasterClanBattleDatabase _db;
		private Dictionary<int, ClanBattleSMapData> _strictPrimaryKeyDictionary;
		private Dictionary<int, ClanBattleSMapData> _lazyPrimaryKeyDictionary;
		private Dictionary<int, List<ClanBattleSMapData>> _dictionaryOfListWithClanBattleId;

		[global::OpenPCR.Migration("e97a89e7-2af4-46a0-9e2f-9e4292d32b20")]
		public MasterClanBattleSMapData(MasterClanBattleDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<int, ClanBattleSMapData>();
			_dictionaryOfListWithClanBattleId = new Dictionary<int, List<ClanBattleSMapData>>();
			_db = db;
		}

		[global::OpenPCR.Migration("f3ff568e-3dd6-48e4-9f95-94af83aaa4cf")]
		public ClanBattleSMapData Get(int id)
		{
			ClanBattleSMapData value = null;
			if (_strictPrimaryKeyDictionary != null)
				_strictPrimaryKeyDictionary.TryGetValue(id, out value);
			else if (!_lazyPrimaryKeyDictionary.TryGetValue(id, out value))
			{
				value = _db != null ? _SelectOne(id) : null;
				_lazyPrimaryKeyDictionary[id] = value;
			}
			return value;
		}

		[global::OpenPCR.Migration("1c08a602-ee2b-4eea-8a9e-d4305ee59bf2")]
		public List<ClanBattleSMapData> GetListWithClanBattleId(int clan_battle_id)
		{ throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleSMapData::GetListWithClanBattleId(System.Int32) (single-mode clan battle preset-effect difficulty)"); }

		[global::OpenPCR.Migration("dc53cda5-5810-4f14-8035-fecb3cd60051")]
		private ClanBattleSMapData _SelectOne(int id)
		{
			// SQLite master-row production is outside battle core; no empty row or fallback map is invented.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleSMapData::_SelectOne");
		}

		[global::OpenPCR.Migration("6a7d9f3c-1c23-43c5-84a1-772f89d86760")]
		private List<ClanBattleSMapData> _ListSelectWithClanBattleId(int clan_battle_id)
		{
			if (_db == null)
				throw new System.NullReferenceException();
			// SQLite map-list production is outside battle core; native query order and independent list cache are not replaced by dictionary filtering.
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterClanBattleSMapData::_ListSelectWithClanBattleId");
		}

		[global::OpenPCR.Migration("8c829ed6-4cbd-4408-9d79-534b737e8638")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
			_strictPrimaryKeyDictionary = null;
			_dictionaryOfListWithClanBattleId = null;
		}
	}
}
