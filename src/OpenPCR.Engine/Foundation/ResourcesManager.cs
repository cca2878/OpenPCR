using global::OpenPCR.Foundation;
using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;

namespace OpenPCR.Foundation
{
	public class ResourcesManager : MonoBehaviour, IManager
	{
		private bool useAssetBundle = true;

		[global::OpenPCR.Migration("198be786-4939-42bf-8609-7f172ca66dd1")]
		public ResourcesManager()
		{
		}

		[global::OpenPCR.Migration("88616877-99e7-481a-8255-d6345156f015")]
		public bool IsUseAssetBundle()
		{
			return useAssetBundle;
		}
	}
}
