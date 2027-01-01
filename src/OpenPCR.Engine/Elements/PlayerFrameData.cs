namespace Elements
{
	public class PlayerFrameData
	{
		public int FrameId { get; private set; }
		public long ExpireTime { get; private set; }

		[global::OpenPCR.Migration("9099fb5a-69c6-47af-8f68-5c321d611f8d")]
		public PlayerFrameData()
		{
			initializePlayerFrameData();
		}

		[global::OpenPCR.Migration("ae4b664f-ee3c-4016-a07f-f4b59c7a07f2")]
		private void initializePlayerFrameData()
		{
			FrameId = 0;
			ExpireTime = 0;
		}
	}
}
