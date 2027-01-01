using System.Runtime.CompilerServices;

namespace Elements
{
	public class KaiserBattleIniSetting
	{
		public global::System.Int32 SupportLvBand { get; private set; }
		public global::System.Int32 SupportLimit { get; private set; }
		public global::System.Single AllowableDamageCoefficient { get; private set; }
		public global::System.Int32 AllowableEnemyPoint { get; private set; }
		public global::System.Int32 AllowableBarrierPoint { get; private set; }
		public global::System.Int32 RemainingCountMax { get; private set; }

		[global::OpenPCR.Migration("71ce1f12-dce6-4e5a-a9ae-8fef9654203f")]
		public KaiserBattleIniSetting()
		{
			initializeKaiserBattleIniSetting();
		}

		[global::OpenPCR.Migration("ffa7cae1-0cd8-4b32-9424-5fe1d84780bd")]
		private void initializeKaiserBattleIniSetting()
		{
			SupportLvBand = 0;
			SupportLimit = 0;
			AllowableDamageCoefficient = 0f;
			AllowableEnemyPoint = 0;
			AllowableBarrierPoint = 0;
			RemainingCountMax = 0;
		}
	}
}
