using global::OpenPCR.DbStubs;
using System.Collections.Generic;
using System.Linq;
namespace Elements.Data
{
	public class MasterTalentFormationBonus : AbstractMasterData
	{
		public class TalentFormationBonus
		{

			private global::System.Collections.Generic.List<System.Int32> bonusValueList;

			protected global::System.Int32 _formation_bonus_id;

			protected global::System.Int32 _talent_bonus_1;

			protected global::System.Int32 _talent_bonus_2;

			protected global::System.Int32 _talent_bonus_3;

			protected global::System.Int32 _talent_bonus_4;

			protected global::System.Int32 _talent_bonus_5;

			[global::OpenPCR.ImplicitMigration("d5dcae97-4e3a-4da6-a590-c6583feb41a9")]
			public global::System.Int32 talent_bonus_1 => _talent_bonus_1;

			[global::OpenPCR.ImplicitMigration("bc7badfe-144a-42de-bfe8-653547c126b8")]
			public global::System.Int32 talent_bonus_2 => _talent_bonus_2;

			[global::OpenPCR.ImplicitMigration("c3ad3a1f-f7d3-4477-bbc3-16c54cf37b8f")]
			public global::System.Int32 talent_bonus_3 => _talent_bonus_3;

			[global::OpenPCR.ImplicitMigration("ff20764b-9574-4263-b572-a0a3958cab98")]
			public global::System.Int32 talent_bonus_4 => _talent_bonus_4;

			[global::OpenPCR.ImplicitMigration("0075254d-1d81-4f77-9527-50a66ef99d43")]
			public global::System.Int32 talent_bonus_5 => _talent_bonus_5;

			[global::OpenPCR.Migration("6d7e3b8d-73f9-4e06-b7ef-53eed0bad103")]
			public TalentFormationBonus(int formation_bonus_id = 0, int talent_bonus_1 = 0, int talent_bonus_2 = 0, int talent_bonus_3 = 0, int talent_bonus_4 = 0, int talent_bonus_5 = 0)
			{
				_formation_bonus_id = formation_bonus_id;
				_talent_bonus_1 = talent_bonus_1;
				_talent_bonus_2 = talent_bonus_2;
				_talent_bonus_3 = talent_bonus_3;
				_talent_bonus_4 = talent_bonus_4;
				_talent_bonus_5 = talent_bonus_5;
				SetUp();
			}

			[global::OpenPCR.Migration("3d3c4ad9-7208-43c7-93ca-498600ce5488")]
			public long GetBonusValue(int _count)
			{
				return bonusValueList[(_count >= 5 ? 5 : _count) - 1];
			}

			[global::OpenPCR.Migration("a014ccde-d635-4cc7-af29-4cdd21173e96")]
			public void SetUp()
			{
				var values = new List<int>();
				values.Add(talent_bonus_1);
				values.Add(talent_bonus_2);
				values.Add(talent_bonus_3);
				values.Add(talent_bonus_4);
				values.Add(talent_bonus_5);
				bonusValueList = values;
			}
		}

		private global::Elements.Data.MasterTalentDatabase _db;

		private global::System.Collections.Generic.Dictionary<System.Int32, Elements.Data.MasterTalentFormationBonus.TalentFormationBonus> _lazyPrimaryKeyDictionary;

		[global::OpenPCR.Migration("58284288-da47-4c0a-8fe0-3927c36f88c4")]
		public MasterTalentFormationBonus(global::Elements.Data.MasterTalentDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new global::System.Collections.Generic.Dictionary<System.Int32, Elements.Data.MasterTalentFormationBonus.TalentFormationBonus>();
			_db = db;
		}

		[global::OpenPCR.Migration("9102032d-1ea3-4a56-ac83-0a0a05310dec")]
		public global::Elements.Data.MasterTalentFormationBonus.TalentFormationBonus GetDefaultBonusData()
		{
			return Get(1);
		}

		[global::OpenPCR.Migration("512f8191-cdbf-4fcf-881b-2e3b84d5387a")]
		public global::Elements.Data.MasterTalentFormationBonus.TalentFormationBonus Get(int formation_bonus_id)
		{
			if (!_lazyPrimaryKeyDictionary.TryGetValue(formation_bonus_id, out TalentFormationBonus value))
			{
				value = _db != null ? _SelectOne(formation_bonus_id) : null;
				_lazyPrimaryKeyDictionary[formation_bonus_id] = value;
			}
			return value;
		}

		[global::OpenPCR.Migration("65b4e1ae-f58b-4b5c-9a9e-e43286832081")]
		private global::Elements.Data.MasterTalentFormationBonus.TalentFormationBonus _SelectOne(int formation_bonus_id)
		{
			PreparedQuery query = _db.GetSelectQuery_TalentFormationBonus();
			if (query == null) return null;
			TalentFormationBonus value = null;
			if (query.BindInt(1, formation_bonus_id))
			{
				if (query.Step()) value = _CreateCachedOrmByQueryResult(query);
				query.Reset();
			}
			return value;
		}

		[global::OpenPCR.Migration("9971f7c5-e971-4a0d-80c0-af32494fa0a4")]
		private global::Elements.Data.MasterTalentFormationBonus.TalentFormationBonus _CreateCachedOrmByQueryResult(global::OpenPCR.DbStubs.Query query)
		{
			int id = query.GetInt(0);
			if (!_lazyPrimaryKeyDictionary.TryGetValue(id, out TalentFormationBonus value))
			{
				int argument1 = query.GetInt(1);
				int argument2 = query.GetInt(2);
				int argument3 = query.GetInt(3);
				int argument4 = query.GetInt(4);
				int argument5 = query.GetInt(5);
				value = new TalentFormationBonus(id, argument1, argument2, argument3, argument4, argument5);
				_lazyPrimaryKeyDictionary.Add(id, value);
			}
			return value;
		}

		[global::OpenPCR.Migration("c541e261-84a7-46ac-b197-1a4cc46b2293")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
		}
	}
}
