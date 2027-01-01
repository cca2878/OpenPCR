using global::OpenPCR.Runtime.Api;
namespace Elements
{
	[global::System.Serializable]
	public class BundleRelationRecord
	{
		[global::OpenPCR.Runtime.Api.SerializeField]
		public eBundleId ParentBundleId;
		[global::OpenPCR.Runtime.Api.SerializeField]
		public long ParentBundleIndex;
		[global::OpenPCR.Runtime.Api.SerializeField]
		public BundleRelationBundleIdAndIndex[] ChildBundleIdAndIndexArray;
		[global::OpenPCR.Migration("6eded272-c4d0-4b81-8264-7e5d07433d05")]
		public BundleRelationRecord(eBundleId _parentBundleId, long _parentBundleIndex, BundleRelationBundleIdAndIndex[] _childBundleIdAndIndexArray)
		{
			ParentBundleId = _parentBundleId;
			ParentBundleIndex = _parentBundleIndex;
			ChildBundleIdAndIndexArray = _childBundleIdAndIndexArray;
		}
	}
}
