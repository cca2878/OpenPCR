using System.Collections.Generic;

namespace Elements.Data
{
	public class MasterTalentWeakness : AbstractMasterData
	{
		public class TalentWeakness
		{
			protected global::System.Int32 _resist_id;
			protected global::System.Int32 _talent_1;
			protected global::System.Int32 _talent_2;
			protected global::System.Int32 _talent_3;
			protected global::System.Int32 _talent_4;
			protected global::System.Int32 _talent_5;
			public List<int> TalentWeaknessPercentList { get; private set; }
			public global::System.Int32 talent_1 { [global::OpenPCR.Migration("1c825fcc-43c1-40d6-a724-e39dfa2ecb5d")] get { return _talent_1; } }
			public global::System.Int32 talent_2 { [global::OpenPCR.Migration("e01393e5-35b0-4b8e-84c9-6678f0b3f3e6")] get { return _talent_2; } }
			public global::System.Int32 talent_3 { [global::OpenPCR.Migration("fa406ceb-5f10-421c-97a9-e6cf67536ae8")] get { return _talent_3; } }
			public global::System.Int32 talent_4 { [global::OpenPCR.Migration("7b997dfa-61a7-4b59-9bb1-b93d2e0eef3b")] get { return _talent_4; } }
			public global::System.Int32 talent_5 { [global::OpenPCR.Migration("221ee9f5-69b6-4c53-9aad-66a9083fd6cf")] get { return _talent_5; } }

			[global::OpenPCR.Migration("db39384f-6446-4ded-a95d-4275537f1d82")]
			public TalentWeakness(int resist_id = 0, int talent_1 = 0, int talent_2 = 0, int talent_3 = 0, int talent_4 = 0, int talent_5 = 0)
			{
				_resist_id = resist_id;
				_talent_1 = talent_1;
				_talent_2 = talent_2;
				_talent_3 = talent_3;
				_talent_4 = talent_4;
				_talent_5 = talent_5;
				SetUp();
			}

			[global::OpenPCR.Migration("b8cfe40a-4728-4c35-9f51-e6389cce32af")]
			public void SetUp()
			{
				var values = new List<int>();
				values.Add(talent_1);
				values.Add(talent_2);
				values.Add(talent_3);
				values.Add(talent_4);
				values.Add(talent_5);
				TalentWeaknessPercentList = values;
			}
		}

		private MasterTalentDatabase _db;
		private Dictionary<int, TalentWeakness> _lazyPrimaryKeyDictionary;

		[global::OpenPCR.Migration("0adefbc5-b954-4fbc-bc2d-ee6dde8ffcad")]
		public MasterTalentWeakness(MasterTalentDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<int, TalentWeakness>();
			_db = db;
		}

		[global::OpenPCR.Migration("14fe974a-7302-4b78-87e1-072f911a090e")]
		public TalentWeakness Get(int resist_id)
		{
			if (!_lazyPrimaryKeyDictionary.TryGetValue(resist_id, out TalentWeakness value))
			{
				value = _db != null ? _SelectOne(resist_id) : null;
				_lazyPrimaryKeyDictionary[resist_id] = value;
			}
			return value;
		}

		[global::OpenPCR.Migration("220b62f9-d2d5-4055-8d2d-886d542e4478")]
		private TalentWeakness _SelectOne(int resist_id)
		{
			if (_db == null)
				throw new System.NullReferenceException();
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterTalentWeakness::_SelectOne(Int32): Native MasterTalentDatabase.GetSelectQuery_TalentWeakness and BindInt(1)/Step/ORM caching require the SQLite input producer.");
		}

		[global::OpenPCR.Migration("a9065cb0-deff-4e27-bd12-762721ff05dd")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
		}
	}
}
