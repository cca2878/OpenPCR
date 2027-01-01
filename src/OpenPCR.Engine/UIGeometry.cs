using global::OpenPCR.Runtime.Api;

namespace OpenPCR.UICompat
{
	public class UIGeometry
	{
		public BetterList<Vector3> verts = new BetterList<Vector3>();
		public BetterList<Vector2> uvs = new BetterList<Vector2>();
		public BetterList<Color32> cols = new BetterList<Color32>();
		private BetterList<Vector3> mRtpVerts = new BetterList<Vector3>();

		[global::OpenPCR.Migration("603b8e6c-67e2-46b4-a5b0-8e6db2b6e38a")]
		public UIGeometry()
		{
		}
	}
}
