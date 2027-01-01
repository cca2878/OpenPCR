using global::OpenPCR.Runtime.Api;
using System;

namespace OpenPCR.UICompat
{
	public class UIDrawCall : MonoBehaviour
	{
		[NonSerialized]
		public int widgetCount;
		[NonSerialized]
		public int depthStart = int.MaxValue;
		[NonSerialized]
		public int depthEnd = int.MinValue;
		[NonSerialized]
		public BetterList<Vector3> verts = new BetterList<Vector3>();
		[NonSerialized]
		public BetterList<Vector3> norms = new BetterList<Vector3>();
		[NonSerialized]
		public BetterList<Vector4> tans = new BetterList<Vector4>();
		[NonSerialized]
		public BetterList<Vector2> uvs = new BetterList<Vector2>();
		[NonSerialized]
		public BetterList<Color32> cols = new BetterList<Color32>();
		private Texture mTexture;
		private Material mDynamicMat;
		private bool mRebuildMat = true;
		private int mRenderQueue = 3000;
		[NonSerialized]
		public bool isDirty;

		public Texture mainTexture
		{
			[global::OpenPCR.Migration("2e7bc495-6512-4e4c-a115-4f79e5a27d09")]
			get { return mTexture; }
			[global::OpenPCR.Migration("a8949f75-8708-4135-b7a6-68dc0eff88e6")]
			set
			{
				mTexture = value;
				if (mDynamicMat != null) mDynamicMat.mainTexture = value;
			}
		}

		[global::OpenPCR.Migration("7b623724-6b33-44ac-813b-7b509a298c6a")]
		public UIDrawCall()
		{
		}
	}
}
