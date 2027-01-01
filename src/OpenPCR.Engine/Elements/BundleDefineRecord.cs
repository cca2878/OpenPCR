using global::OpenPCR.Runtime.Api;
namespace Elements
{
	[global::System.Serializable]
	public class BundleDefineRecord
	{
		[global::OpenPCR.Runtime.Api.SerializeField]
		public eBundleId BundleId;
		[global::OpenPCR.Runtime.Api.SerializeField]
		public string PathName;
		[global::OpenPCR.Migration("151d9b48-9be3-4df9-9747-b83eed13fe4a")]
		public BundleDefineRecord(eBundleId _bundleId, string _pathName)
		{
			BundleId = _bundleId;
			PathName = _pathName;
		}
	}
}
