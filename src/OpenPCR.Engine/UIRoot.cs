using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{

	public class UIRoot : MonoBehaviour
	{

		public int manualWidth = 1280;
		public int manualHeight = 720;
		public int minimumHeight = 320;
		public int maximumHeight = 1536;
		public bool fitHeight = true;
		private List<Transform> childObjList = new List<Transform>();

		[global::OpenPCR.Migration("b958cd4b-8ae8-44db-90c3-0c5a76e21229")]
		public UIRoot()
		{
		}
	}
}
