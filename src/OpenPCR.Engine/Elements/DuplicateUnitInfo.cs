using System.Runtime.CompilerServices;

namespace Elements
{
	public class DuplicateUnitInfo
	{
		public global::System.Int32 UnitId { get; private set; }
		public global::System.Int32 Rarity { get; private set; }
		public global::System.Int32 Count { get; private set; }

		[global::OpenPCR.Migration("928e7dc5-ab5e-4476-984e-55ebf85f7a31")]
		public DuplicateUnitInfo()
		{
			initializeDuplicateUnitInfo();
		}

		[global::OpenPCR.Migration("e09c2687-9a06-4d40-ac3e-637b9b86e2a7")]
		private void initializeDuplicateUnitInfo()
		{
			UnitId = 0;
			Rarity = 0;
			Count = 0;
		}
	}
}
