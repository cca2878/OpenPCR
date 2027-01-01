using System.Runtime.CompilerServices;

namespace Elements
{
	public class LogBarrierIniSetting
	{
		public global::System.Int32 Coefficient { get; private set; }
		public global::System.Int32 Threshold { get; private set; }

		[global::OpenPCR.Migration("6643f701-6aa4-4f66-b964-ca0c8aa016b0")]
		public LogBarrierIniSetting()
		{
			initializeLogBarrierIniSetting();
		}

		[global::OpenPCR.Migration("b92725f0-f878-4ca6-a22f-a43c177fb411")]
		private void initializeLogBarrierIniSetting()
		{
			Coefficient = 0;
			Threshold = 0;
		}
	}
}
