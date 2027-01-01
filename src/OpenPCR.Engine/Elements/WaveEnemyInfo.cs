using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class WaveEnemyInfo
	{
		public global::System.Int32 EnemyId { get; private set; }
		public global::System.Int32 DropGold { get; private set; }
		public List<InventoryInfo> DropReward { get; private set; }

		[global::OpenPCR.Migration("498899d9-0135-4cf6-ac10-b1922ac06af3")]
		public WaveEnemyInfo()
		{
			initializeWaveEnemyInfo();
		}

		[global::OpenPCR.Migration("60c79897-454b-4565-bfb5-19baa4569afd")]
		private void initializeWaveEnemyInfo()
		{
			EnemyId = 0;
			DropGold = 0;
			DropReward = new List<InventoryInfo>();
		}
	}
}
