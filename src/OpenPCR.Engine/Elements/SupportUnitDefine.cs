namespace Elements
{
	public class SupportUnitDefine : object
	{
		public class QuestStartParam
		{

			[global::OpenPCR.Migration("78fdef4f-d51b-40d8-be4c-f70b65ca6051")]
			public void Init() { UnitStatus = null; ViewerId = 0L; UnitId = 0; BattleRarity = 0; IsFriend = 0; }


			public int UnitId { get; set; }

			public int BattleRarity { get; set; }

			public int IsFriend { get; set; }

			public global::Elements.SupportUnitStatus UnitStatus { get; set; }


			public long ViewerId { get; set; }

			[global::OpenPCR.Migration("f28b9161-9637-4407-8035-2ce5155c1a6b")]
			public QuestStartParam()
			{
				Init();
			}
		}
		[global::OpenPCR.Migration("ae9ba196-a3a2-41e5-bfa8-60f15c9f1600")]
		public SupportUnitDefine()
		{
		}
	}
}
