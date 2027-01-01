using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public class DungeonUnit
	{
		public global::System.Int32 UnitId { get; private set; }
		public global::System.Int64 Hp { get; private set; }
		public global::System.Int32 Energy { get; private set; }
		public List<SkillLimitCounter> SkillLimitCounter { get; private set; }
		public global::System.Int64 MaxHp { get; private set; }
		public global::System.Int32 Power { get; private set; }
		public global::System.Int32 Level { get; private set; }
		public global::System.Int32 Rarity { get; private set; }
		public global::System.Int32 PromotionLevel { get; private set; }
		public int ConnectRank { get; private set; }
		public int ConnectRankLimit { get; private set; }
		public SkinData SkinData { get; private set; }
		public List<EquipSlot> UniqueEquipSlot { get; private set; }
		public List<ExtraEquipSlot> ExEquipSlot { get; private set; }
		public List<ExtraEquipSlot> CbExEquipSlot { get; private set; }
		public List<PartsInfo> PartsList { get; private set; }

		[global::OpenPCR.Migration("90db5461-b091-4c9c-a185-7c038c37173e")]
		public DungeonUnit()
		{
			initializeDungeonUnit();
		}

		[global::OpenPCR.Migration("7007fc9d-5fc5-4e57-9248-ffbf30cf25e7")]
		private void initializeDungeonUnit()
		{
			UnitId = 0;
			Hp = 0;
			Energy = 0;
			SkillLimitCounter = new List<SkillLimitCounter>();
			MaxHp = 0;
			Power = 0;
			Level = 0;
			Rarity = 0;
			PromotionLevel = 0;
			ConnectRank = 0;
			ConnectRankLimit = 0;
			SkinData = null;
			UniqueEquipSlot = new List<EquipSlot>();
			ExEquipSlot = new List<ExtraEquipSlot>();
			CbExEquipSlot = new List<ExtraEquipSlot>();
			PartsList = new List<PartsInfo>();
		}
	}
}
