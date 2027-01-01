
namespace Elements
{
	public class UserQuestInfo
	{
		public global::System.Int32 QuestId { get; private set; }
		public global::System.Int32 ClearFlg { get; private set; }
		public global::System.Int32 ResultType { get; private set; }
		public global::System.Int32 DailyClearCount { get; private set; }
		public global::System.Int32 DailyRecoveryCount { get; private set; }

		[global::OpenPCR.Migration("5c7f80f2-4a01-4528-bef5-fa12150d0747")]
		private void initializeUserQuestInfo()
		{
			QuestId = 0;
			ClearFlg = 0;
			ResultType = 0;
			DailyClearCount = 0;
			DailyRecoveryCount = 0;
		}

		[global::OpenPCR.Migration("4e339216-ab14-4641-9364-6e040b85b775")]
		public UserQuestInfo()
		{
			initializeUserQuestInfo();
		}

		[global::OpenPCR.Migration("3184731f-19be-414c-b53a-c9da522d66fc")]
		public UserQuestInfo(int _questId, int _clearFlg, int _resultType, int _dailyClearCount, int _dailyRecoveryCount)
		{
			QuestId = _questId;
			ClearFlg = _clearFlg;
			ResultType = _resultType;
			DailyClearCount = _dailyClearCount;
			DailyRecoveryCount = _dailyRecoveryCount;
		}
	}
}
