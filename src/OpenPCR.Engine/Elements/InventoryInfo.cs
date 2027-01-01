using System.Runtime.CompilerServices;

namespace Elements
{
	public class InventoryInfo
	{
		public global::System.Int32 Id { get; private set; }
		public eInventoryType Type { get; private set; }
		public global::System.Int32 Count { get; private set; }
		public global::System.Int32 Received { get; private set; }
		public global::System.Int32 Stock { get; private set; }
		public UnitData UnitData { get; private set; }
		public DuplicateUnitInfo ExchangeData { get; private set; }
		public ExtraEquipInfo ExEquip { get; private set; }

		[global::OpenPCR.Migration("7d038711-bf34-4dfb-a2ad-2b6e223b54f3")]
		public InventoryInfo()
		{
			initializeInventoryInfo();
		}

		[global::OpenPCR.Migration("75da0260-ade6-4bac-bdaa-c17c4fed9f82")]
		private void initializeInventoryInfo()
		{
			Id = 0;
			Type = eInventoryType.INVALID_VALUE;
			Count = -1;
			Received = -1;
			Stock = -1;
			UnitData = null;
			ExchangeData = null;
			ExEquip = null;
		}
	}
}
