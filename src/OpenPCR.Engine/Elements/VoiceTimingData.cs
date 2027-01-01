using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;

namespace Elements
{
	public class VoiceTimingData : ScriptableObject
	{
		public List<VoiceTimingGroup> VoiceTimingGroupList;
		[global::OpenPCR.Migration("281350d4-e890-4220-9857-66859a9483a6")]
		public VoiceTimingData()
		{
		}
	}
}
