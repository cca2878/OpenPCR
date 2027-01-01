using System.Runtime.CompilerServices;

namespace Elements
{
	public class StoryRaidEvenBattletIniSetting
	{
		public global::System.Int32 SupportLimit { get; private set; }
		public global::System.Int32 SupportChangeInterval { get; private set; }
		public global::System.Int32 RemainingCountMax { get; private set; }
		public global::System.Int32 LimitUnitLevel { get; private set; }

		[global::OpenPCR.Migration("054c1c0a-7ac9-4e16-8456-1fc6567346af")]
		public StoryRaidEvenBattletIniSetting()
		{
			initializeStoryRaidEvenBattletIniSetting();
		}

		[global::OpenPCR.Migration("c27f6975-e964-4ab1-aac2-2b13b0ba98ec")]
		private void initializeStoryRaidEvenBattletIniSetting()
		{
			SupportLimit = 0;
			SupportChangeInterval = 0;
			RemainingCountMax = 0;
			LimitUnitLevel = 10;
		}
	}
}
