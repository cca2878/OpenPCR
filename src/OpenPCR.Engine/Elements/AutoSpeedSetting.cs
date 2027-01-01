using System;

namespace Elements
{
	[Serializable]
	public class AutoSpeedSetting
	{
		public SystemSettingDefine.eTypeButtonState ButtonState;
		public bool IsSpeedUp;
		public bool IsAuto;
		public bool IsAllSet;
		[global::OpenPCR.Migration("e7b93f88-a792-4e71-bcca-e1f4ad420431")]
		public AutoSpeedSetting()
		{
			ButtonState = (SystemSettingDefine.eTypeButtonState)0;
		}
	}
}
