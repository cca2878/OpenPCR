namespace Elements.Data
{
	public class MasterHatsuneBossEnemySetting : global::Elements.Data.AbstractMasterData
	{

		[global::OpenPCR.Migration("469c8cfa-17b8-4d10-b923-c297d9e90e69")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneBossEnemySetting::Unload (Hatsune boss event data)");
		}

		public class HatsuneBossEnemySetting
		{
			public global::System.Int32 enemy_identify { [global::OpenPCR.Migration("14811822-91dc-4182-8608-11c1d4b11cab")] get { throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneBossEnemySetting\u002BHatsuneBossEnemySetting::get_enemy_identify():System.Int32 (outside first-phase hatsune-boss boundary)"); } }
			[global::OpenPCR.Migration("0a40af43-91f6-4add-a992-22ea3a408b6f")]
			public HatsuneBossEnemySetting(int boss_id = 0, int enemy_identify = 0, int event_id = 0, int must_kill_flag = 0, int event_boss_treasure_box_id = 0, double reward_gold_coefficient = 0.0, int reward_gold_limit = 0, int detail_offset_x = 0, int detail_offset_y = 0, double detail_scale = 0.0, int map_offset_x = 0, int map_offset_y = 0, double map_scale = 0.0, int map_depth = 0)
			{
				throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneBossEnemySetting+HatsuneBossEnemySetting::.ctor (Hatsune boss event data)");
			}
		}
		[global::OpenPCR.Migration("37f81d1c-5831-4269-8ef6-f72b3ffce0c0")]
		public MasterHatsuneBossEnemySetting(global::Elements.Data.MasterHatsuneDatabase db) : base(db)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterHatsuneBossEnemySetting::.ctor (Hatsune boss event data)");
		}
	}
}
