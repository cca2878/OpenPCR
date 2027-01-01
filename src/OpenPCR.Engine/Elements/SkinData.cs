using System.Runtime.CompilerServices;

namespace Elements
{
	public class SkinData
	{
		public global::System.Int32 IconSkinId { get; private set; }
		public global::System.Int32 SdSkinId { get; private set; }
		public global::System.Int32 StillSkinId { get; private set; }
		public global::System.Int32 MotionId { get; private set; }

		[global::OpenPCR.Migration("c3123c2a-e496-4f09-adde-52faecc88612")]
		public SkinData()
		{
			initializeSkinData();
		}

		[global::OpenPCR.Migration("52d5def3-8739-4271-bf6c-b16a75a35e6f")]
		private void initializeSkinData()
		{
			IconSkinId = 0;
			SdSkinId = 0;
			StillSkinId = 0;
			MotionId = 0;
		}
	}
}
