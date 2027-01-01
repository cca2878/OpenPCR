using System;
namespace Elements
{
	[Serializable]
	public class StoryBattleVoiceTimeLineData
	{
		public float Time;
		public int UnitId;
		public string CueName = string.Empty;
		public string CueSheetName = string.Empty;
		[global::OpenPCR.Migration("15b99888-bd42-421b-ab46-f32d5d629303")]
		public StoryBattleVoiceTimeLineData()
		{
		}
	}

}
