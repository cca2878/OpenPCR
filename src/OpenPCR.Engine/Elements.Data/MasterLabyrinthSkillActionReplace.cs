using System.Collections.Generic;

namespace Elements.Data
{
	public class MasterLabyrinthSkillActionReplace : AbstractMasterData
	{
		private MasterLabyrinthDatabase _db;
		private Dictionary<int, LabyrinthSkillActionReplace> _lazyPrimaryKeyDictionary;

		public class LabyrinthSkillActionReplace
		{
			protected global::System.Int32 _action_id;
			protected global::System.Int32 _class_id;
			protected global::System.Int32 _action_type;
			protected global::System.Int32 _action_detail_1;
			protected global::System.Int32 _action_detail_2;
			protected global::System.Int32 _action_detail_3;
			protected global::System.Double _action_value_1;
			protected global::System.Double _action_value_2;
			protected global::System.Double _action_value_3;
			protected global::System.Double _action_value_4;
			protected global::System.Double _action_value_5;
			protected global::System.Double _action_value_6;
			protected global::System.Double _action_value_7;
			protected global::System.Int32 _target_assignment;
			protected global::System.Int32 _target_area;
			protected global::System.Int32 _target_range;
			protected global::System.Int32 _target_type;
			protected global::System.Int32 _target_number;
			protected global::System.Int32 _target_count;
			protected global::System.String _description;

			public int DependActionId { get; set; }

			[global::OpenPCR.ImplicitMigration("df9108d9-1778-4180-a5a7-8a23468317af")]
			public global::System.Int32 action_id => _action_id;
			[global::OpenPCR.ImplicitMigration("5acfba4e-a792-47a0-9041-f4a4e773a0f7")]
			public global::System.Int32 class_id => _class_id;
			[global::OpenPCR.ImplicitMigration("9a5904bb-1aa9-477b-a0d0-c6ec81a8a0ca")]
			public global::System.Int32 action_type => _action_type;
			[global::OpenPCR.ImplicitMigration("86ea445a-ae31-44bf-b079-8653768e7b04")]
			public global::System.Int32 action_detail_1 => _action_detail_1;
			[global::OpenPCR.ImplicitMigration("c9a91b07-f9a8-4cd9-860c-cc2bc8f4821e")]
			public global::System.Int32 action_detail_2 => _action_detail_2;
			[global::OpenPCR.ImplicitMigration("671cba83-3331-48a1-b9b6-e3f742011ff5")]
			public global::System.Int32 action_detail_3 => _action_detail_3;
			[global::OpenPCR.ImplicitMigration("a8e351a1-c0a4-4ab0-a581-5baec155041f")]
			public global::System.Double action_value_1 => _action_value_1;
			[global::OpenPCR.ImplicitMigration("4698c965-8c6a-4c26-806f-77d42061db31")]
			public global::System.Double action_value_2 => _action_value_2;
			[global::OpenPCR.ImplicitMigration("17075d9a-5e88-450d-a61b-7afa3b175563")]
			public global::System.Double action_value_3 => _action_value_3;
			[global::OpenPCR.ImplicitMigration("1f4f4efa-0c68-42e2-8d8d-92daa35f92c7")]
			public global::System.Double action_value_4 => _action_value_4;
			[global::OpenPCR.ImplicitMigration("bd3a5871-052b-48ba-98cf-8259939f2dbd")]
			public global::System.Double action_value_5 => _action_value_5;
			[global::OpenPCR.ImplicitMigration("79131e9d-f477-44d6-a8ab-497468facd61")]
			public global::System.Double action_value_6 => _action_value_6;
			[global::OpenPCR.ImplicitMigration("1edf7176-7c40-4932-858f-fa72404e7f86")]
			public global::System.Double action_value_7 => _action_value_7;
			[global::OpenPCR.ImplicitMigration("989b0d3e-b5c1-4837-a6e2-c70a82655d34")]
			public global::System.Int32 target_assignment => _target_assignment;
			[global::OpenPCR.ImplicitMigration("dcd4dcf0-3deb-4603-bdb2-b22d36a6ba2a")]
			public global::System.Int32 target_area => _target_area;
			[global::OpenPCR.ImplicitMigration("519acfaa-a414-4e95-a735-45c1fd22e46d")]
			public global::System.Int32 target_range => _target_range;
			[global::OpenPCR.ImplicitMigration("864365b8-eb5f-4ef6-b6bd-0b5ec5ddd8f0")]
			public global::System.Int32 target_type => _target_type;
			[global::OpenPCR.ImplicitMigration("988c6ec0-6631-479d-9c09-45b5872868bd")]
			public global::System.Int32 target_number => _target_number;
			[global::OpenPCR.ImplicitMigration("e55c6a53-31e3-44c7-932b-45ebfdc450a9")]
			public global::System.Int32 target_count => _target_count;
			[global::OpenPCR.ImplicitMigration("9e94e44e-b646-4d51-8383-e5beb289043a")]
			public global::System.String description => _description;

			[global::OpenPCR.Migration("2493cb50-4523-4d53-bca6-c6de6d3c58ed")]
			public LabyrinthSkillActionReplace(int action_id = 0, int class_id = 0, int action_type = 0, int action_detail_1 = 0, int action_detail_2 = 0, int action_detail_3 = 0, double action_value_1 = 0.0, double action_value_2 = 0.0, double action_value_3 = 0.0, double action_value_4 = 0.0, double action_value_5 = 0.0, double action_value_6 = 0.0, double action_value_7 = 0.0, int target_assignment = 0, int target_area = 0, int target_range = 0, int target_type = 0, int target_number = 0, int target_count = 0, string description = "")
			{
				_action_id = action_id;
				_class_id = class_id;
				_action_type = action_type;
				_action_detail_1 = action_detail_1;
				_action_detail_2 = action_detail_2;
				_action_detail_3 = action_detail_3;
				_action_value_1 = action_value_1;
				_action_value_2 = action_value_2;
				_action_value_3 = action_value_3;
				_action_value_4 = action_value_4;
				_action_value_5 = action_value_5;
				_action_value_6 = action_value_6;
				_action_value_7 = action_value_7;
				_target_assignment = target_assignment;
				_target_area = target_area;
				_target_range = target_range;
				_target_type = target_type;
				_target_number = target_number;
				_target_count = target_count;
				_description = description;
			}

			[global::OpenPCR.Migration("2e11f97d-ffed-48e7-b4d5-fa296ed78cba")]
			public static implicit operator MasterSkillAction.SkillAction(LabyrinthSkillActionReplace _data)
			{
				if (_data == null) return null;
				var result = new MasterSkillAction.SkillAction(
					_data.action_id, _data.class_id, unchecked((ushort)(int)_data.action_type), _data.action_detail_1, _data.action_detail_2, _data.action_detail_3, _data.action_value_1, _data.action_value_2, _data.action_value_3, _data.action_value_4, _data.action_value_5, _data.action_value_6, _data.action_value_7, _data.target_assignment, _data.target_area, _data.target_range, _data.target_type, _data.target_number, _data.target_count, _data.description, "");
				result.DependActionId = _data.DependActionId;
				return result;
			}
		}

		[global::OpenPCR.Migration("f6261466-575a-475c-8db3-bc0df8bed740")]
		public MasterLabyrinthSkillActionReplace(MasterLabyrinthDatabase db) : base(db)
		{
			_lazyPrimaryKeyDictionary = new Dictionary<int, LabyrinthSkillActionReplace>();
			_db = db;
		}

		[global::OpenPCR.Migration("4f9bbd87-ad35-4877-9852-56e0f4d9d243")]
		public LabyrinthSkillActionReplace Get(int action_id)
		{
			if (!_lazyPrimaryKeyDictionary.TryGetValue(action_id, out var value))
			{
				value = _db != null ? _SelectOne(action_id) : null;
				_lazyPrimaryKeyDictionary[action_id] = value;
			}
			return value;
		}

		[global::OpenPCR.Migration("e63c657c-0a10-433e-8da5-1680229e423d")]
		private LabyrinthSkillActionReplace _SelectOne(int action_id)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterLabyrinthSkillActionReplace._SelectOne: persistent Master database resource row production");
		}

		[global::OpenPCR.Migration("d6bf33a9-89b4-4017-8c57-f1e2204db07b")]
		public override void Unload()
		{
			_lazyPrimaryKeyDictionary = null;
		}
	}
}
