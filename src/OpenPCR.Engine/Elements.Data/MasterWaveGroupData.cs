using System.Collections.Generic;

namespace Elements.Data
{
	[global::System.Reflection.DefaultMember("Item")]
	public class MasterWaveGroupData : AbstractMasterData
	{
		[global::OpenPCR.Migration("d30ff483-195e-45b1-b702-0f66f3b5f6ee")]
		public MasterWaveGroupData(MasterQuestDatabase db) : base(db)
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterWaveGroupData.ctor: outside guild/training data production");
		}

		[global::OpenPCR.Migration("489ce976-ed2e-4229-8d7b-69b00cd2afd3")]
		public override void Unload()
		{
			throw new global::OpenPCR.OutOfBoundaryException("MasterWaveGroupData.Unload: outside guild/training data production");
		}

		public class WaveGroupData
		{
			public List<EnemyInfo> EnemyInfos;
			[global::OpenPCR.Migration("bfa67382-ab0b-40d0-a7df-451b88ce15d6")]
			public WaveGroupData(int id = 0, int wave_group_id = 0, int odds = 0, int enemy_id_1 = 0, int drop_gold_1 = 0, int drop_reward_id_1 = 0, int enemy_id_2 = 0, int drop_gold_2 = 0, int drop_reward_id_2 = 0, int enemy_id_3 = 0, int drop_gold_3 = 0, int drop_reward_id_3 = 0, int enemy_id_4 = 0, int drop_gold_4 = 0, int drop_reward_id_4 = 0, int enemy_id_5 = 0, int drop_gold_5 = 0, int drop_reward_id_5 = 0, int guest_enemy_id = 0, int guest_lane = 0)
			{
				throw new global::OpenPCR.OutOfBoundaryException("MasterWaveGroupData.WaveGroupData.ctor: outside guild/training data production");
			}

			public class EnemyInfo
			{
				public int EnemyId;
				public int Gold;
				public int EnemyDropId;
				[global::OpenPCR.Migration("19828f8c-d9f7-4ca3-ac97-181373c3e9c2")]
				public EnemyInfo(int _id, int _gold, int _drop)
				{
					EnemyId = _id;
					Gold = _gold;
					EnemyDropId = _drop;
				}
			}
		}
	}
}
