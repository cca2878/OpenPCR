using System.Collections.Generic;
using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterUnitEnemyData : AbstractMasterData
	{
		private MasterUnitDatabase _db;
		private Dictionary<int, UnitEnemyData> _strictPrimaryKeyDictionary;
		private Dictionary<int, UnitEnemyData> _lazyPrimaryKeyDictionary;
		[global::OpenPCR.Migration("3a92b511-3eb1-4c06-852a-ce72c9bbb906")]
		public UnitEnemyData Get(int unit_id)
		{
			UnitEnemyData value = null;
			if (_strictPrimaryKeyDictionary != null)
			{
				_strictPrimaryKeyDictionary.TryGetValue(unit_id, out value);
				return value;
			}
			if (!_lazyPrimaryKeyDictionary.TryGetValue(unit_id, out value))
			{
				value = _db != null ? _SelectOne(unit_id) : null;
				_lazyPrimaryKeyDictionary[unit_id] = value;
			}
			return value;
		}
		[global::OpenPCR.Migration("05246c72-2bc7-48f2-9fbe-65d6a02ca50c")]
		private UnitEnemyData _SelectOne(int unit_id)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterUnitEnemyData._SelectOne SQLite query production and ORM mapping");
		}
		public class UnitEnemyData
		{
			protected global::System.Int32 _unit_id;
			protected global::System.String _unit_name;
			protected global::System.Int32 _prefab_id;
			protected global::System.Int32 _motion_type;
			protected global::System.Int32 _se_type;
			protected global::System.Int32 _move_speed;
			protected global::System.Int32 _search_area_width;
			protected global::System.Int32 _atk_type;
			protected global::System.Double _normal_atk_cast_time;
			protected global::System.Int32 _cutin;
			protected global::System.Int32 _cutin_star6;
			protected global::System.Int32 _visual_change_flag;
			protected global::System.String _comment;

			public global::System.Int32 unit_id
			{
				[global::OpenPCR.Migration("c5c55e60-28c4-4167-af09-fc8d843917fe")]
				get { return _unit_id; }
			}
			public global::System.String unit_name
			{
				[global::OpenPCR.Migration("a4b8644c-57c8-4b00-9b61-29b519344aa1")]
				get { return _unit_name; }
			}
			public global::System.Int32 prefab_id
			{
				[global::OpenPCR.Migration("11b4e6b2-aa0c-490b-ba47-10a0ce6c38aa")]
				get { return _prefab_id; }
			}
			public global::System.Int32 motion_type
			{
				[global::OpenPCR.Migration("b68cd879-f45a-4d97-b5dd-cd6ff614fab5")]
				get { return _motion_type; }
			}
			public global::System.Int32 se_type
			{
				[global::OpenPCR.Migration("52f85c10-c573-413c-92ed-a47dea99e888")]
				get { return _se_type; }
			}
			public global::System.Int32 move_speed
			{
				[global::OpenPCR.Migration("7912d3bb-bd1c-4848-b5c0-5bca63c9dee2")]
				get { return _move_speed; }
			}
			public global::System.Int32 search_area_width
			{
				[global::OpenPCR.Migration("4067fba1-5337-493b-aaf2-cac6ee7858fd")]
				get { return _search_area_width; }
			}
			public global::System.Int32 atk_type
			{
				[global::OpenPCR.Migration("14694019-bdae-4c0a-b543-124019255531")]
				get { return _atk_type; }
			}
			public global::System.Double normal_atk_cast_time
			{
				[global::OpenPCR.Migration("11c0eee1-f216-4421-8647-77a084bf11c8")]
				get { return _normal_atk_cast_time; }
			}
			public global::System.Int32 cutin
			{
				[global::OpenPCR.Migration("7ad513eb-272d-4e72-ba8f-01c99cca863a")]
				get { return _cutin; }
			}
			public global::System.Int32 cutin_star6
			{
				[global::OpenPCR.Migration("2a983a64-9d32-4b2d-a46b-ab3fd06425fc")]
				get { return _cutin_star6; }
			}
			public global::System.Int32 visual_change_flag
			{
				[global::OpenPCR.Migration("31617968-9a4f-4a0f-a122-b4f24fcba8ed")]
				get { return _visual_change_flag; }
			}
			public global::System.String comment
			{
				[global::OpenPCR.Migration("d011dd57-58c1-4133-968a-7c642c3d971a")]
				get { return _comment; }
			}
			[global::OpenPCR.Migration("05e05234-c0ba-44b3-9057-9030c246a15b")]
			public UnitEnemyData(int unit_id = 0, string unit_name = "", int prefab_id = 0, int motion_type = 0, int se_type = 0, int move_speed = 0, int search_area_width = 0, int atk_type = 0, double normal_atk_cast_time = 0.0, int cutin = 0, int cutin_star6 = 0, int visual_change_flag = 0, string comment = "")
			{
				_unit_id = unit_id;
				_unit_name = unit_name;
				_prefab_id = prefab_id;
				_motion_type = motion_type;
				_se_type = se_type;
				_move_speed = move_speed;
				_search_area_width = search_area_width;
				_atk_type = atk_type;
				_normal_atk_cast_time = normal_atk_cast_time;
				_cutin = cutin;
				_cutin_star6 = cutin_star6;
				_visual_change_flag = visual_change_flag;
				_comment = comment;
			}
		}
		[global::OpenPCR.Migration("5af9df02-326e-495b-99ff-e1c9be2a850d")]
		public MasterUnitEnemyData(MasterUnitDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<int, UnitEnemyData>();
			_db = db;
		}
		[global::OpenPCR.Migration("5d37feb0-5795-41f7-972b-f4099f0f31e6")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
			_strictPrimaryKeyDictionary = null;
		}
	}

}
