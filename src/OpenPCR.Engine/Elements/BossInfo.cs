
namespace Elements
{
	public class BossInfo
	{
		public int OrderNum { get; private set; }
		public int LapNum { get; private set; }
		public int Phase { get; private set; }
		public int EnemyId { get; private set; }
		public global::System.Int64 MaxHp { get; private set; }
		public global::System.Int64 CurrentHp { get; private set; }

		[global::OpenPCR.Migration("e5742317-1d50-4cb5-a916-90e1d9c1e68c")]
		public BossInfo()
		{
			initializeBossInfo();
		}

		[global::OpenPCR.Migration("33c4bd73-a39d-4cd7-9b37-8ec355766415")]
		private void initializeBossInfo()
		{
			OrderNum = 0;
			LapNum = 0;
			Phase = 0;
			EnemyId = 0;
			MaxHp = 0;
			CurrentHp = 0;
		}
	}
}
