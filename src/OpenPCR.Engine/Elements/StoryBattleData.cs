using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;

namespace Elements
{
	public class StoryBattleData : MonoBehaviour
	{
		public float StartPosition;
		public List<StoryBattleTimeLineData> TimeLineData = new List<StoryBattleTimeLineData>();
		public bool IsUseVoiceTimeLine;
		public List<StoryBattleVoiceTimeLineData> VoiceTimeLineData = new List<StoryBattleVoiceTimeLineData>();
		[global::OpenPCR.Migration("b809326d-7d80-4902-a0ab-a01426561c73")]
		public StoryBattleData()
		{
		}
	}
}
