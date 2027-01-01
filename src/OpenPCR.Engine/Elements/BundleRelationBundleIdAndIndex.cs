using global::OpenPCR.Runtime.Api;
using System;

namespace Elements
{
	[Serializable]
	public class BundleRelationBundleIdAndIndex : IEquatable<BundleRelationBundleIdAndIndex>
	{
		[global::OpenPCR.Runtime.Api.SerializeField]
		public eBundleId BundleId;
		[global::OpenPCR.Runtime.Api.SerializeField]
		public long Index;
		[global::OpenPCR.Migration("402797f1-4dae-4957-a0f3-55644045b23a")]
		public BundleRelationBundleIdAndIndex(eBundleId _bundleId, long _index = 0L)
		{
			BundleId = _bundleId;
			Index = _index;
		}

		[global::OpenPCR.Migration("1fa44eb7-8056-40ee-8db9-55e11d94776d")]
		public bool Equals(BundleRelationBundleIdAndIndex _it)
		{
			if (_it == null)
			{
				return false;
			}

			if (BundleId == _it.BundleId)
			{
				return Index == _it.Index;
			}

			return false;
		}
	}
}
