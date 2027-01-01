using System.Runtime.CompilerServices;

namespace Elements
{
	public class TowerSetting
	{
		public global::System.Int32 InitialEnergy { get; private set; }
		public global::System.Int32 TimeupHpPenalty { get; private set; }
		public global::System.Int32 TimeupEnergyPenalty { get; private set; }
		public global::System.Int32 SupportRentalCostCoefficient { get; private set; }
		public global::System.Int32 ReduceEnemyEnergyValue { get; private set; }
		public global::System.Int32 ReduceEnemyEnergyLowerLimit { get; private set; }
		public global::System.Int32 GetClearedExQuestInterval { get; private set; }
		public global::System.Int32 SupportLvBand { get; private set; }
		public global::System.Int32 UsableUnitCount { get; private set; }

		[global::OpenPCR.Migration("ca7e2517-34fd-414f-b0de-18a920a7635c")]
		public TowerSetting()
		{
			initializeTowerSetting();
		}

		[global::OpenPCR.Migration("1a427f44-05e3-448a-a623-ee64a82f4042")]
		private void initializeTowerSetting()
		{
			InitialEnergy = 0;
			TimeupHpPenalty = 0;
			TimeupEnergyPenalty = 0;
			SupportRentalCostCoefficient = 0;
			ReduceEnemyEnergyValue = 0;
			ReduceEnemyEnergyLowerLimit = 0;
			GetClearedExQuestInterval = 0;
			SupportLvBand = 0;
			UsableUnitCount = 0;
		}
	}
}
