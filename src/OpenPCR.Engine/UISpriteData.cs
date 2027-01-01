using System;

namespace OpenPCR.UICompat
{
	[Serializable]
	public class UISpriteData
	{
		public string name = "Sprite";

		[global::OpenPCR.Migration("17a942a8-fe28-408c-8fc3-38147a45e64d")]
		public UISpriteData()
		{
		}
	}
}
