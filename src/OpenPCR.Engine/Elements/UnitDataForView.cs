using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class UnitDataForView
	{
		public global::System.Int32 Id { get; private set; }
		public global::System.Int32 UnitLevel { get; private set; }
		public global::System.Int32 UnitRarity { get; private set; }
		public global::System.Int32 BattleRarity { get; private set; }
		public ePromotionLevel PromotionLevel { get; private set; }
		public int ConnectRank { get; private set; }
		public int ConnectRankLimit { get; private set; }
		public global::System.Int32 Power { get; private set; }
		public SkinData SkinData { get; private set; }
		public List<EquipSlot> UniqueEquipSlot { get; private set; }
		public List<ExtraEquipSlot> ExEquipSlot { get; private set; }
		public List<ExtraEquipSlot> CbExEquipSlot { get; private set; }

		[global::OpenPCR.Migration("004246f8-4a88-44c7-bc14-3f50909236d4")]
		public UnitDataForView()
		{
			initializeUnitDataForView();
		}

		[global::OpenPCR.Migration("a93e6fef-6988-4c21-b6e4-a030a9d2feb7")]
		private void initializeUnitDataForView()
		{
			Id = 0;
			UnitLevel = 0;
			UnitRarity = 0;
			BattleRarity = 0;
			PromotionLevel = ePromotionLevel.INVALID_VALUE;
			Power = 0;
			SkinData = null;
			UniqueEquipSlot = new List<EquipSlot>();
			ExEquipSlot = new List<ExtraEquipSlot>();
			CbExEquipSlot = new List<ExtraEquipSlot>();
			ConnectRank = 0;
			ConnectRankLimit = 0;
		}
	}
}
