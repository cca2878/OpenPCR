using System.Runtime.CompilerServices;

namespace Elements
{
	public class TrialBattleSupportUnit
	{
		public UnitDataLight UnitData { get; private set; }
		public global::System.Int64 OwnerViewerId { get; private set; }
		public global::System.String OwnerName { get; private set; }
		public UnitData UnitParamData { get; private set; }

		[global::OpenPCR.Migration("8e52a49d-8c84-4a3c-b119-3089aedab6b0")]
		public TrialBattleSupportUnit()
		{
			initializeTrialBattleSupportUnit();
		}

		[global::OpenPCR.Migration("3b73d4a2-98ec-4016-a957-3c6b505e7600")]
		private void initializeTrialBattleSupportUnit()
		{
			UnitData = null;
			OwnerViewerId = 0;
			OwnerName = null;
			UnitParamData = null;
		}
	}
}
