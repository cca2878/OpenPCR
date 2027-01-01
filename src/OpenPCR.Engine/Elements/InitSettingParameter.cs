using System.Runtime.CompilerServices;

namespace Elements
{
	public class InitSettingParameter
	{
		public InitSettingEquipment EquipStr;
		public QuestSetting QuestSetting;
		public InitSettingUnit Unit;
		public ArenaSetting Arena;
		public GrandArenaSetting GrandArena;
		public LimitSetting Limit;
		public DungeonSetting DungeonSetting;
		public ClanSetting ClanSetting;
		public ClanBattleSetting ClanBattleSetting;
		public RoomSetting RoomSetting;
		public FriendSetting FriendSetting;
		public RecoverChallengeCountSetting RecoverChallengeCountSetting;
		public RecoverChallengeCountSetting VeryHardRecoverChallengeCountSetting;
		public TowerSetting TowerSetting;
		public SendApi SendApi;
		public BattleLogType BattleLogType;
		public NormalGachaSetting NormalGachaSetting;
		public RecoverChallengeCountSetting HatsuneRecoverChallengeCountSetting;
		public CartoonSetting CartoonSetting;
		public UniqueEquipSetting UniqueEquipSetting;
		public RecoverChallengeCountSetting EquipRecoverChallengeCount;
		public RecoverChallengeCountSetting HighRarityEquipRecoverChallengeCount;
		public UnreadStoryNoticeSetting UnreadStoryNoticeSetting;
		public FriendSupportUnitIniSetting FriendSupportUnitSetting;
		public BulkSkipSetting BulkSkipSetting;
		public KaiserBattleIniSetting KaiserBattleIniSetting;
		public StoryRaidEvenBattletIniSetting LegionBattleIniSetting;
		public StoryRaidEvenBattletIniSetting StoryRaidEventBattleIniSetting;
		public SerialCodeIniSetting SerialCodeSetting;
		public TravelIniSetting TravelSetting;
		public ExEquipIniSetting ExEquipSetting;
		public SpecialFesDiscountIniSetting SpecialFesDiscountIniSetting;
		public LogBarrierIniSetting LogBarrierIniSetting;
		public int ArenaSkipUpperRank { get; private set; }
		public MaxOnceConsumeGoldSetting MaxOnceConsumeGoldSetting { get; private set; }

		[global::OpenPCR.Migration("12f2f991-0370-410d-bdc7-e042cc21581b")]
		public InitSettingParameter(IniSetting setting)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.InitSettingParameter::.ctor(Elements.IniSetting) (full login settings)");
		}
	}
}
