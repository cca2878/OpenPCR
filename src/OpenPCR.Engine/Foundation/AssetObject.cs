using global::OpenPCR.Runtime.Api;

namespace OpenPCR.Foundation
{
	public class AssetObject
	{
		public string basePath { get; private set; }

		public Object baseObject { get; private set; }

		[global::OpenPCR.Migration("b699d74c-3d6f-4882-b4df-652cae84553e")]
		public AssetObject(string path, Object obj)
		{
			basePath = path;
			baseObject = obj;
		}
	}
}
