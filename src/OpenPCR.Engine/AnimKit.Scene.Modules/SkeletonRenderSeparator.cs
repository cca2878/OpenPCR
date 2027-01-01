using global::OpenPCR.AnimKit.Scene.Modules;
using global::OpenPCR.Runtime.Api;
using System.Collections.Generic;

namespace OpenPCR.AnimKit.Scene.Modules
{

	public class SkeletonRenderSeparator : MonoBehaviour
	{
		public bool copyPropertyBlock = true;
		public bool copyMeshRendererFlags = true;
		public List<SkeletonPartsRenderer> partsRenderers = new List<SkeletonPartsRenderer>();

		[global::OpenPCR.Migration("65732405-4767-4f0d-9633-94db2da67eed")]
		public SkeletonRenderSeparator()
		{
		}
	}
}
