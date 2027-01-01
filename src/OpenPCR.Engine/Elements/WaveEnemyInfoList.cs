using System.Collections.Generic;
namespace Elements
{
	public class WaveEnemyInfoList
	{
		public List<WaveEnemyInfo> EnemyInfoList { get; private set; }
		[global::OpenPCR.Migration("2d8139f9-a423-4127-a6e7-e306033dd32e")]
		public WaveEnemyInfoList() { initializeWaveEnemyInfoList(); }
		[global::OpenPCR.Migration("91237185-f878-4ae9-9de3-6420d706b12f")]
		private void initializeWaveEnemyInfoList() { EnemyInfoList = new List<WaveEnemyInfo>(); }
	}
}
