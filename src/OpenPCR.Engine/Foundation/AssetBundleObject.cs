using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace OpenPCR.Foundation
{
	public class AssetBundleObject
	{
		public AssetBundle assetBundle { get; set; }
		public List<AssetObject> objectArray { get; set; }

		[global::OpenPCR.Migration("f5057a21-02e1-48cb-b9bf-a62d0cba7c9e")]
		public AssetBundleObject()
		{
			assetBundle = null;
			objectArray = new List<AssetObject>();
		}
	}
}
