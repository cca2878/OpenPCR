using System;

namespace Elements
{
	[Serializable]
	public class VoiceTimingGroup
	{
		public int VoiceGroupId;
		public VoiceTimingSet ConstantVelocity;
		public VoiceTimingSet DoubleSpeed;
		[global::OpenPCR.Migration("d3659bab-45d5-4823-a13e-bfbd0b9c285c")]
		public VoiceTimingGroup(int _VoiceGroupId, VoiceTimingSet _ConstantVelocity, VoiceTimingSet _DoubleSpeed)
		{
			VoiceGroupId = _VoiceGroupId;
			ConstantVelocity = _ConstantVelocity;
			DoubleSpeed = _DoubleSpeed;
		}
	}
}
