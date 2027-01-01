namespace Elements.Data
{
	public class MasterDungeonSpecialEnemySetting : AbstractMasterData
	{
		[global::OpenPCR.Migration("fc2b1a6d-bdae-42eb-8b20-15415aa2608b")]
		public MasterDungeonSpecialEnemySetting(MasterDungeonDatabase db) : base(db)
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterDungeonSpecialEnemySetting.ctor: outside guild/training data production");
		}

		[global::OpenPCR.Migration("7b04ed57-cc34-459d-8118-d7249604324a")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterDungeonSpecialEnemySetting.Unload: outside guild/training data production");
		}

		public class DungeonSpecialEnemySetting
		{
			protected global::System.Int32 _id;
			protected global::System.Int32 _special_battle_id;
			protected global::System.Int32 _enemy_identify;
			protected global::System.Int32 _disp_order;
			protected global::System.Boolean _must_kill_flag;
			protected global::System.Double _detail_offset_x;
			protected global::System.Double _detail_offset_y;
			protected global::System.Double _detail_scale;

			[global::OpenPCR.Migration("8cf8f5e9-b84d-479f-b0d5-853396621eb2")]
			public DungeonSpecialEnemySetting(int id = 0, int special_battle_id = 0, int enemy_identify = 0, int disp_order = 0, bool must_kill_flag = false, double detail_offset_x = 0, double detail_offset_y = 0, double detail_scale = 0)
			{
				_id = id;
				_special_battle_id = special_battle_id;
				_enemy_identify = enemy_identify;
				_disp_order = disp_order;
				_must_kill_flag = must_kill_flag;
				_detail_offset_x = detail_offset_x;
				_detail_offset_y = detail_offset_y;
				_detail_scale = detail_scale;
			}
		}
	}
}
