using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class ClanBattleSupportUnit
	{
		public UnitData UnitData { get; private set; }
		public global::System.Int32 CurrentSupportUnit { get; private set; }
		public global::System.Int32 StockIndex { get; private set; }
		public global::System.Int64 OwnerViewerId { get; private set; }
		public global::System.String OwnerName { get; private set; }
		public global::System.Int32 RemainingCount { get; private set; }

		[global::OpenPCR.Migration("cae85c57-f04b-4d81-bcc1-86fab6b49aa7")]
		public ClanBattleSupportUnit()
		{
			initializeClanBattleSupportUnit();
		}

		[global::OpenPCR.Migration("6140fe1b-f57e-4139-8f19-75a8bb5cd8b6")]
		private void initializeClanBattleSupportUnit()
		{
			UnitData = null;
			CurrentSupportUnit = 0;
			StockIndex = 0;
			OwnerViewerId = 0;
			OwnerName = null;
			RemainingCount = 0;
		}
	}
}
