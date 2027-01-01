using System.Collections.Generic;
using global::OpenPCR.DbStubs;

namespace Elements.Data
{
	public class MasterSpaceBattleData : AbstractMasterData
	{
		public class SpaceBattleData
		{

			[global::OpenPCR.Migration("702e906d-a4e7-4406-a3ae-15cb6bb01303")]
			public SpaceBattleData(int space_battle_id = 0, int space_enemy_id = 0, int limit_time = 0, int clear_reward_group = 0, int background = 0, string sheet_id = "", string que_id = "", int result_boss_position_y = 0, int quest_detail_bg_id = 0, int quest_detail_bg_position = 0, string quest_name = "")
			{
				throw new global::OpenPCR.OutOfBoundaryException("Elements.Data.MasterSpaceBattleData+SpaceBattleData::.ctor (Space event data)");
			}
		}
		[global::OpenPCR.Migration("4ef1675f-7edb-450c-ba38-c6314a754108")]
		public MasterSpaceBattleData(MasterSpaceDatabase db) : base(db)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.MasterSpaceBattleData::MasterSpaceBattleData(Elements.MasterSpaceDatabase)");
		}

		[global::OpenPCR.Migration("21f5b437-4b2b-4dd6-98d1-5b7abdd18d50")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.MasterSpaceBattleData::Unload()");
		}
	}
}
